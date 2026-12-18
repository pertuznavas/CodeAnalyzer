using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R031 – Detecta búsquedas lineales repetidas dentro de loops que suelen degradar a O(n^2).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ProbableQuadraticSearchInLoopRule : BaseAnalyzerRule
{
    private static readonly HashSet<string> PredicateSearchMethodNames = new(StringComparer.Ordinal)
    {
        "Any",
        "FirstOrDefault",
        "SingleOrDefault",
        "Count",
    };

    public override string RuleId => RuleIds.R031;
    public override string Title => "Búsqueda lineal repetida dentro de loop";
    public override string MessageFormat =>
        "La búsqueda '{0}' sobre '{1}' dentro del loop probablemente degrada a O(n^2). Considere precalcular o usar HashSet/Dictionary.";
    public override string Description =>
        "Detecta patrones de búsquedas lineales repetidas dentro de loops, como Contains/Any/FirstOrDefault " +
        "sobre colecciones lineales, que suelen degradar a complejidad cuadrática.";
    public override string Category => "Performance";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeInvocation(ctx, descriptor),
            SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeInvocation(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var invocation = (InvocationExpressionSyntax)ctx.Node;
        var loopVariables = GetEnclosingLoopVariables(invocation, ctx.SemanticModel, ctx.CancellationToken);
        if (loopVariables.IsDefaultOrEmpty)
            return;

        var candidate = TryBuildCandidate(invocation, ctx.SemanticModel, ctx.CancellationToken, loopVariables);
        if (candidate is null)
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            invocation.GetLocation(),
            candidate.MethodName,
            candidate.CollectionDisplayName));
    }

    private static SearchCandidate? TryBuildCandidate(
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        ImmutableArray<ISymbol> loopVariables)
    {
        return TryBuildContainsCandidate(invocation, semanticModel, cancellationToken, loopVariables)
            ?? TryBuildPredicateSearchCandidate(invocation, semanticModel, cancellationToken, loopVariables);
    }

    private static SearchCandidate? TryBuildContainsCandidate(
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        ImmutableArray<ISymbol> loopVariables)
    {
        if (!TryGetInvokedMethod(invocation, semanticModel, cancellationToken, out var methodSymbol))
            return null;

        if (methodSymbol.Name != "Contains")
            return null;

        if (!TryGetInvocationTarget(invocation, methodSymbol, out var collectionExpression, out var searchArgument))
            return null;

        if (!ReferencesAnyLoopVariable(searchArgument, semanticModel, cancellationToken, loopVariables))
            return null;

        if (!IsProbablyLinearCollection(collectionExpression, semanticModel, cancellationToken))
            return null;

        return new SearchCandidate("Contains", collectionExpression.WithoutTrivia().ToString());
    }

    private static SearchCandidate? TryBuildPredicateSearchCandidate(
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        ImmutableArray<ISymbol> loopVariables)
    {
        if (!TryGetSearchSourceAndPredicate(invocation, semanticModel, cancellationToken, out var sourceExpression, out var predicateBody, out var methodName))
            return null;

        if (!ReferencesAnyLoopVariable(predicateBody, semanticModel, cancellationToken, loopVariables))
            return null;

        if (!IsProbablyLinearCollection(sourceExpression, semanticModel, cancellationToken))
            return null;

        return new SearchCandidate(methodName, sourceExpression.WithoutTrivia().ToString());
    }

    private static bool TryGetInvokedMethod(
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        out IMethodSymbol methodSymbol)
    {
        methodSymbol = null!;
        if (semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol symbol)
            return false;

        methodSymbol = symbol;
        return true;
    }

    private static bool TryGetInvocationTarget(
        InvocationExpressionSyntax invocation,
        IMethodSymbol methodSymbol,
        out ExpressionSyntax collectionExpression,
        out ExpressionSyntax searchArgument)
    {
        collectionExpression = null!;
        searchArgument = null!;

        if (invocation.ArgumentList.Arguments.Count == 0)
            return false;

        if (invocation.Expression is MemberAccessExpressionSyntax memberAccess)
        {
            collectionExpression = memberAccess.Expression;
            searchArgument = invocation.ArgumentList.Arguments[0].Expression;
            return true;
        }

        if (methodSymbol.IsExtensionMethod && invocation.ArgumentList.Arguments.Count >= 2)
        {
            collectionExpression = invocation.ArgumentList.Arguments[0].Expression;
            searchArgument = invocation.ArgumentList.Arguments[1].Expression;
            return true;
        }

        return false;
    }

    private static bool TryGetSearchSourceAndPredicate(
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        out ExpressionSyntax sourceExpression,
        out ExpressionSyntax predicateBody,
        out string methodName)
    {
        sourceExpression = null!;
        predicateBody = null!;
        methodName = string.Empty;

        if (!TryGetInvokedMethod(invocation, semanticModel, cancellationToken, out var methodSymbol))
            return false;

        methodName = methodSymbol.Name;
        if (!PredicateSearchMethodNames.Contains(methodName))
            return false;

        if (TryGetPredicateFromDirectInvocation(invocation, methodSymbol, out sourceExpression, out predicateBody))
            return true;

        if (TryGetPredicateFromWhereChain(invocation, semanticModel, cancellationToken, out sourceExpression, out predicateBody))
            return true;

        return false;
    }

    private static bool TryGetPredicateFromDirectInvocation(
        InvocationExpressionSyntax invocation,
        IMethodSymbol methodSymbol,
        out ExpressionSyntax sourceExpression,
        out ExpressionSyntax predicateBody)
    {
        sourceExpression = null!;
        predicateBody = null!;

        var lambda = invocation.ArgumentList.Arguments
            .Select(argument => argument.Expression)
            .OfType<LambdaExpressionSyntax>()
            .FirstOrDefault();

        if (lambda is null)
            return false;

        if (invocation.Expression is MemberAccessExpressionSyntax memberAccess)
        {
            sourceExpression = memberAccess.Expression;
            predicateBody = GetLambdaBody(lambda);
            return true;
        }

        if (methodSymbol.IsExtensionMethod && invocation.ArgumentList.Arguments.Count >= 2)
        {
            sourceExpression = invocation.ArgumentList.Arguments[0].Expression;
            predicateBody = GetLambdaBody(lambda);
            return true;
        }

        return false;
    }

    private static bool TryGetPredicateFromWhereChain(
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        out ExpressionSyntax sourceExpression,
        out ExpressionSyntax predicateBody)
    {
        sourceExpression = null!;
        predicateBody = null!;

        if (invocation.Expression is not MemberAccessExpressionSyntax { Expression: InvocationExpressionSyntax innerInvocation })
            return false;

        if (!TryGetInvokedMethod(innerInvocation, semanticModel, cancellationToken, out var innerMethod))
            return false;

        if (innerMethod.Name != "Where")
            return false;

        var lambda = innerInvocation.ArgumentList.Arguments
            .Select(argument => argument.Expression)
            .OfType<LambdaExpressionSyntax>()
            .FirstOrDefault();

        if (lambda is null)
            return false;

        if (innerInvocation.Expression is MemberAccessExpressionSyntax innerMemberAccess)
        {
            sourceExpression = innerMemberAccess.Expression;
            predicateBody = GetLambdaBody(lambda);
            return true;
        }

        if (innerMethod.IsExtensionMethod && innerInvocation.ArgumentList.Arguments.Count >= 2)
        {
            sourceExpression = innerInvocation.ArgumentList.Arguments[0].Expression;
            predicateBody = GetLambdaBody(lambda);
            return true;
        }

        return false;
    }

    private static ExpressionSyntax GetLambdaBody(LambdaExpressionSyntax lambda) =>
        lambda.Body switch
        {
            ExpressionSyntax expression => expression,
            BlockSyntax block => block.DescendantNodes().OfType<ReturnStatementSyntax>().Select(statement => statement.Expression).FirstOrDefault(expression => expression is not null)!,
            _ => throw new InvalidOperationException("Unsupported lambda body.")
        };

    private static ImmutableArray<ISymbol> GetEnclosingLoopVariables(
        SyntaxNode node,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var builder = ImmutableArray.CreateBuilder<ISymbol>();

        foreach (var ancestor in node.Ancestors())
        {
            switch (ancestor)
            {
                case ForEachStatementSyntax forEach:
                    var forEachSymbol = semanticModel.GetDeclaredSymbol(forEach, cancellationToken);
                    if (forEachSymbol is not null)
                        builder.Add(forEachSymbol);
                    break;

                case ForStatementSyntax forStatement when forStatement.Declaration is not null:
                    foreach (var variable in forStatement.Declaration.Variables)
                    {
                        var symbol = semanticModel.GetDeclaredSymbol(variable, cancellationToken);
                        if (symbol is not null)
                            builder.Add(symbol);
                    }
                    break;
            }
        }

        return builder.ToImmutable();
    }

    private static bool ReferencesAnyLoopVariable(
        SyntaxNode expression,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        ImmutableArray<ISymbol> loopVariables)
    {
        foreach (var identifier in expression.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
        {
            var symbol = semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol;
            if (symbol is not null && loopVariables.Any(loopVariable => SymbolEqualityComparer.Default.Equals(loopVariable, symbol)))
                return true;
        }

        return false;
    }

    private static bool IsProbablyLinearCollection(
        ExpressionSyntax collectionExpression,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var type = semanticModel.GetTypeInfo(collectionExpression, cancellationToken).Type;
        if (type is null || type.SpecialType == SpecialType.System_String)
            return false;

        if (type is IArrayTypeSymbol)
            return true;

        if (type is INamedTypeSymbol namedType)
        {
            if (IsEfficientLookupType(namedType))
                return false;

            if (ImplementsEfficientLookup(namedType))
                return false;
        }

        return ImplementsEnumerable(type);
    }

    private static bool IsEfficientLookupType(INamedTypeSymbol type)
    {
        var original = type.OriginalDefinition;
        var namespaceName = original.ContainingNamespace.ToDisplayString();
        return namespaceName == "System.Collections.Generic"
            && original.Name is "HashSet" or "Dictionary";
    }

    private static bool ImplementsEfficientLookup(INamedTypeSymbol type) =>
        type.AllInterfaces.Any(interfaceType =>
            interfaceType.ContainingNamespace.ToDisplayString() == "System.Collections.Generic"
            && interfaceType.Name is "ISet" or "IDictionary" or "IReadOnlyDictionary");

    private static bool ImplementsEnumerable(ITypeSymbol type) =>
        type.AllInterfaces.Any(interfaceType =>
            interfaceType.SpecialType == SpecialType.System_Collections_IEnumerable
            || interfaceType.ContainingNamespace.ToDisplayString() == "System.Collections.Generic"
               && interfaceType.Name == "IEnumerable");

    private sealed class SearchCandidate(string methodName, string collectionDisplayName)
    {
        public string MethodName { get; } = methodName;

        public string CollectionDisplayName { get; } = collectionDisplayName;
    }
}
