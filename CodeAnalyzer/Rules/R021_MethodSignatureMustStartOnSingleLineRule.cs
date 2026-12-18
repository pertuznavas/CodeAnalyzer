using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R021 – La firma del método o función local debe comenzar en una sola línea:
/// modificadores, tipo de retorno y nombre.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MethodSignatureMustStartOnSingleLineRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R021;
    public override string Title => "La firma del método debe iniciar en una sola línea";
    public override string MessageFormat => "La firma del miembro '{0}' debe tener en la misma línea los modificadores, el tipo de retorno y el nombre.";
    public override string Description => "Los modificadores, el tipo de retorno y el nombre del método o función local deben escribirse en la misma línea para mantener una firma consistente.";
    public override string Category => "Formato";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeNode(ctx, descriptor),
            SyntaxKind.MethodDeclaration,
            SyntaxKind.LocalFunctionStatement);
    }

    private static void AnalyzeNode(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        if (ctx.Node is MethodDeclarationSyntax methodDeclaration)
        {
            AnalyzeMethodDeclaration(ctx, descriptor, methodDeclaration);
            return;
        }

        if (ctx.Node is LocalFunctionStatementSyntax localFunction)
        {
            AnalyzeLocalFunction(ctx, descriptor, localFunction);
        }
    }

    private static void AnalyzeMethodDeclaration(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        MethodDeclarationSyntax methodDeclaration)
    {
        var signatureStartLine = GetSignatureStartLine(methodDeclaration.Modifiers, methodDeclaration.ReturnType);
        var identifierLine = GetLine(methodDeclaration.Identifier.GetLocation());

        if (signatureStartLine == identifierLine)
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            methodDeclaration.Identifier.GetLocation(),
            methodDeclaration.Identifier.ValueText));
    }

    private static void AnalyzeLocalFunction(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        LocalFunctionStatementSyntax localFunction)
    {
        var signatureStartLine = GetSignatureStartLine(localFunction.Modifiers, localFunction.ReturnType);
        var identifierLine = GetLine(localFunction.Identifier.GetLocation());

        if (signatureStartLine == identifierLine)
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            localFunction.Identifier.GetLocation(),
            localFunction.Identifier.ValueText));
    }

    private static int GetSignatureStartLine(SyntaxTokenList modifiers, TypeSyntax returnType)
    {
        if (modifiers.Count > 0)
            return GetLine(modifiers[0].GetLocation());

        return GetLine(returnType.GetLocation());
    }

    private static int GetLine(Location location) => location.GetLineSpan().StartLinePosition.Line;
}