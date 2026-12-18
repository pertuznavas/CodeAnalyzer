using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System;
using System.Linq;
using System.Threading;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R030 – Para validar colecciones nulas o vacías debe usarse EnumerableExtensions.IsNullOrEmpty.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UseEnumerableExtensionsIsNullOrEmptyRule : BaseAnalyzerRule
{
    private const string RecommendedCall = "Backend.Config.Utils.Extensions.EnumerableExtensions.IsNullOrEmpty";
    private const string RecommendedExtensionsNamespace = "Backend.Config.Utils.Extensions";
    private const string RecommendedExtensionsTypeName = "EnumerableExtensions";
    private const string RecommendedMethodName = "IsNullOrEmpty";

    public override string RuleId => RuleIds.R030;
    public override string Title => "Use EnumerableExtensions.IsNullOrEmpty para validar colecciones";
    public override string MessageFormat =>
        "Use '" + RecommendedCall + "' en lugar del patrón manual para validar si la colección '{0}' es nula o vacía.";
    public override string Description =>
        "Las validaciones manuales de null o vacío sobre colecciones deben reemplazarse por " +
        "Backend.Config.Utils.Extensions.EnumerableExtensions.IsNullOrEmpty para unificar estilo y legibilidad.";
    public override string Category => "Skill";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeLogicalOrExpression(ctx, descriptor),
            SyntaxKind.LogicalOrExpression);
    }

    private static void AnalyzeLogicalOrExpression(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var logicalOr = (BinaryExpressionSyntax)ctx.Node;
        if (IsInsideRecommendedImplementation(logicalOr, ctx.SemanticModel, ctx.CancellationToken))
            return;

        var leftNullTarget = ExtractNullCheckedTarget(logicalOr.Left);
        var rightNullTarget = ExtractNullCheckedTarget(logicalOr.Right);

        var leftEmptyTarget = ExtractEmptyCheckedTarget(logicalOr.Left, ctx.SemanticModel, ctx.CancellationToken);
        var rightEmptyTarget = ExtractEmptyCheckedTarget(logicalOr.Right, ctx.SemanticModel, ctx.CancellationToken);

        var matchedTarget = MatchTargets(leftNullTarget, rightEmptyTarget, ctx.SemanticModel, ctx.CancellationToken)
            ?? MatchTargets(rightNullTarget, leftEmptyTarget, ctx.SemanticModel, ctx.CancellationToken);

        if (matchedTarget is null)
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            logicalOr.GetLocation(),
            matchedTarget.ToString()));
    }

    private static bool IsInsideRecommendedImplementation(
        BinaryExpressionSyntax logicalOr,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var method = logicalOr.FirstAncestorOrSelf<MethodDeclarationSyntax>();
        if (method is null || method.Identifier.ValueText != RecommendedMethodName)
            return false;

        var methodSymbol = semanticModel.GetDeclaredSymbol(method, cancellationToken);
        if (methodSymbol is null || methodSymbol.Name != RecommendedMethodName)
            return false;

        var containingType = methodSymbol.ContainingType;
        return containingType is not null
            && containingType.Name == RecommendedExtensionsTypeName
            && containingType.ContainingNamespace.ToDisplayString() == RecommendedExtensionsNamespace;
    }

    private static ExpressionSyntax? MatchTargets(
        ExpressionSyntax? nullTarget,
        ExpressionSyntax? emptyTarget,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (nullTarget is null || emptyTarget is null)
            return null;

        if (!AreEquivalentTargets(nullTarget, emptyTarget, semanticModel, cancellationToken))
            return null;

        if (!IsCollectionTarget(emptyTarget, semanticModel, cancellationToken))
            return null;

        return emptyTarget;
    }

    private static ExpressionSyntax? ExtractNullCheckedTarget(
        ExpressionSyntax expression)
    {
        expression = Unwrap(expression);

        if (expression is BinaryExpressionSyntax binary
            && binary.IsKind(SyntaxKind.EqualsExpression))
        {
            if (IsNullLiteral(binary.Left))
                return Unwrap(binary.Right);

            if (IsNullLiteral(binary.Right))
                return Unwrap(binary.Left);
        }

        if (expression is IsPatternExpressionSyntax isPattern
            && isPattern.Pattern is ConstantPatternSyntax { Expression: LiteralExpressionSyntax literal }
            && literal.IsKind(SyntaxKind.NullLiteralExpression))
        {
            return Unwrap(isPattern.Expression);
        }

        return null;
    }

    private static ExpressionSyntax? ExtractEmptyCheckedTarget(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        expression = Unwrap(expression);

        var negatedAnyTarget = TryGetNegatedAnyTarget(expression, semanticModel, cancellationToken);
        if (negatedAnyTarget is not null)
            return negatedAnyTarget;

        return expression is BinaryExpressionSyntax binary
            ? TryGetEqualityEmptyTarget(binary, semanticModel, cancellationToken)
                ?? TryGetRelationalEmptyTarget(binary)
            : null;
    }

    private static ExpressionSyntax? TryGetNegatedAnyTarget(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        return expression is PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.LogicalNotExpression } prefix
            ? TryGetAnyTarget(prefix.Operand, semanticModel, cancellationToken)
            : null;
    }

    private static ExpressionSyntax? TryGetEqualityEmptyTarget(
        BinaryExpressionSyntax binary,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (!binary.IsKind(SyntaxKind.EqualsExpression))
            return null;

        return TryGetZeroComparedTarget(binary.Left, binary.Right)
            ?? TryGetZeroComparedTarget(binary.Right, binary.Left)
            ?? TryGetFalseComparedAnyTarget(binary.Left, binary.Right, semanticModel, cancellationToken)
            ?? TryGetFalseComparedAnyTarget(binary.Right, binary.Left, semanticModel, cancellationToken);
    }

    private static ExpressionSyntax? TryGetRelationalEmptyTarget(BinaryExpressionSyntax binary)
    {
        if (binary.IsKind(SyntaxKind.LessThanOrEqualExpression) && IsZero(binary.Right))
            return TryGetCountOrLengthTarget(binary.Left);

        if (binary.IsKind(SyntaxKind.LessThanExpression) && IsOne(binary.Right))
            return TryGetCountOrLengthTarget(binary.Left);

        return null;
    }

    private static ExpressionSyntax? TryGetZeroComparedTarget(
        ExpressionSyntax candidateLiteral,
        ExpressionSyntax candidateCountOrLength)
    {
        return IsZero(candidateLiteral)
            ? TryGetCountOrLengthTarget(candidateCountOrLength)
            : null;
    }

    private static ExpressionSyntax? TryGetFalseComparedAnyTarget(
        ExpressionSyntax candidateLiteral,
        ExpressionSyntax candidateAnyCall,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        return IsBooleanLiteral(candidateLiteral, false)
            ? TryGetAnyTarget(candidateAnyCall, semanticModel, cancellationToken)
            : null;
    }

    private static ExpressionSyntax? TryGetCountOrLengthTarget(
        ExpressionSyntax expression)
    {
        expression = Unwrap(expression);

        if (expression is MemberAccessExpressionSyntax memberAccess
            && memberAccess.Name.Identifier.ValueText is "Count" or "Length")
        {
            return Unwrap(memberAccess.Expression);
        }

        return null;
    }

    private static ExpressionSyntax? TryGetAnyTarget(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        expression = Unwrap(expression);

        if (expression is not InvocationExpressionSyntax invocation)
            return null;

        if (semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol symbol || symbol.Name != "Any")
            return null;

        if (invocation.ArgumentList.Arguments.Count == 0
            && invocation.Expression is MemberAccessExpressionSyntax memberAccess)
        {
            return Unwrap(memberAccess.Expression);
        }

        if (invocation.ArgumentList.Arguments.Count >= 1)
            return Unwrap(invocation.ArgumentList.Arguments[0].Expression);

        return null;
    }

    private static bool AreEquivalentTargets(
        ExpressionSyntax left,
        ExpressionSyntax right,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var leftSymbol = semanticModel.GetSymbolInfo(left, cancellationToken).Symbol;
        var rightSymbol = semanticModel.GetSymbolInfo(right, cancellationToken).Symbol;

        if (leftSymbol is not null && rightSymbol is not null)
            return SymbolEqualityComparer.Default.Equals(leftSymbol, rightSymbol);

        return string.Equals(
            left.WithoutTrivia().ToString(),
            right.WithoutTrivia().ToString(),
            StringComparison.Ordinal);
    }

    private static bool IsCollectionTarget(
        ExpressionSyntax target,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var type = semanticModel.GetTypeInfo(target, cancellationToken).Type;
        if (type is null || type.SpecialType == SpecialType.System_String)
            return false;

        if (type is IArrayTypeSymbol)
            return true;

        return type.AllInterfaces.Any(interfaceType =>
            interfaceType.SpecialType == SpecialType.System_Collections_IEnumerable
            || interfaceType.Name == "IEnumerable"
               && interfaceType.ContainingNamespace.ToDisplayString() == "System.Collections.Generic");
    }

    private static ExpressionSyntax Unwrap(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
            expression = parenthesized.Expression;

        return expression;
    }

    private static bool IsNullLiteral(ExpressionSyntax expression) =>
        Unwrap(expression) is LiteralExpressionSyntax literal
        && literal.IsKind(SyntaxKind.NullLiteralExpression);

    private static bool IsZero(ExpressionSyntax expression) =>
        IsNumericLiteral(expression, 0);

    private static bool IsOne(ExpressionSyntax expression) =>
        IsNumericLiteral(expression, 1);

    private static bool IsNumericLiteral(ExpressionSyntax expression, int expectedValue)
    {
        expression = Unwrap(expression);
        return expression is LiteralExpressionSyntax literal
            && literal.IsKind(SyntaxKind.NumericLiteralExpression)
            && literal.Token.ValueText == expectedValue.ToString();
    }

    private static bool IsBooleanLiteral(ExpressionSyntax expression, bool expectedValue)
    {
        expression = Unwrap(expression);
        return expression is LiteralExpressionSyntax literal
            && literal.IsKind(expectedValue ? SyntaxKind.TrueLiteralExpression : SyntaxKind.FalseLiteralExpression);
    }
}
