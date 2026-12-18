using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R019 – Los métodos y funciones locales que puedan expresarse
/// con cuerpo de expresión deben usar esa forma.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MethodShouldUseExpressionBodyRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R019;
    public override string Title => "El método debe usar cuerpo de expresión";
    public override string MessageFormat => "El miembro '{0}' puede escribirse como cuerpo de expresión.";
    public override string Description => "Cuando un método o función local tiene una única instrucción convertible a cuerpo de expresión, debe escribirse usando la sintaxis => para simplificar el código.";
    public override string Category => "Estilo";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeMethod(ctx, descriptor),
            SyntaxKind.MethodDeclaration,
            SyntaxKind.LocalFunctionStatement);
    }

    private static void AnalyzeMethod(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        if (ctx.Node is MethodDeclarationSyntax method)
        {
            AnalyzeMethodDeclaration(ctx, descriptor, method);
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
        MethodDeclarationSyntax method)
    {
        if (method.ExpressionBody is not null)
            return;

        if (method.Body is null)
            return;

        if (method.Modifiers.Any(SyntaxKind.AbstractKeyword) ||
            method.Modifiers.Any(SyntaxKind.ExternKeyword) ||
            method.Modifiers.Any(SyntaxKind.PartialKeyword))
        {
            return;
        }

        if (!CanUseExpressionBody(method.Body))
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            method.Identifier.GetLocation(),
            method.Identifier.ValueText));
    }

    private static void AnalyzeLocalFunction(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        LocalFunctionStatementSyntax localFunction)
    {
        if (localFunction.ExpressionBody is not null)
            return;

        if (localFunction.Body is null)
            return;

        if (!CanUseExpressionBody(localFunction.Body))
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            localFunction.Identifier.GetLocation(),
            localFunction.Identifier.ValueText));
    }

    private static bool CanUseExpressionBody(BlockSyntax body)
    {
        if (body.Statements.Count != 1)
            return false;

        var statement = body.Statements[0];

        return statement is ReturnStatementSyntax returnStatement && returnStatement.Expression is not null
            || statement is ExpressionStatementSyntax
            || statement is ThrowStatementSyntax;
    }
}