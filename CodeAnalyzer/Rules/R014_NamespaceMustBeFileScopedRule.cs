using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R014 – El namespace debe declararse en formato file-scoped:
/// namespace Mi.Namespace;
/// y no en formato con llaves:
/// namespace Mi.Namespace { }
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NamespaceMustBeFileScopedRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R014;
    public override string Title => "El namespace debe declararse con punto y coma";
    public override string MessageFormat => "El namespace '{0}' debe declararse con punto y coma y no con llaves.";
    public override string Description => "Los namespaces deben declararse en formato file-scoped para evitar líneas e indentación innecesarias.";
    public override string Category => "Convención";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeNamespace(ctx, descriptor),
            SyntaxKind.NamespaceDeclaration);
    }

    private static void AnalyzeNamespace(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var namespaceDeclaration = (NamespaceDeclarationSyntax)ctx.Node;
        if (namespaceDeclaration.Name is null)
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            namespaceDeclaration.Name.GetLocation(),
            namespaceDeclaration.Name.ToString()));
    }
}