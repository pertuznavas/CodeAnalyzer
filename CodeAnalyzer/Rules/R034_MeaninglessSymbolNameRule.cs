using CodeAnalyzer.Base;
using CodeAnalyzer.Common;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Generic;
using System.Linq;

namespace CodeAnalyzer.Rules;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MeaninglessSymbolNameRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R034;
    public override string Title => "Uso de nombre prohibido en símbolo";
    public override string MessageFormat => "El símbolo '{0}' usa un nombre o token prohibido. Debe renombrarlo.";
    public override string Description => "Los nombres de tipos, miembros y namespaces no deben incluir nombres o tokens prohibidos por la convención del proyecto.";
    public override string Category => "Nomenclatura";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);
        var options = AnalyzerConfigurationLoader.GetRuleOptions<MeaninglessSymbolNameRuleOptions>(settings, RuleIds.R034);
        var forbiddenNames = MeaninglessNameRuleSupport.BuildForbiddenNames(settings, options);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeNamedType(ctx, descriptor, forbiddenNames),
            SyntaxKind.ClassDeclaration,
            SyntaxKind.RecordDeclaration,
            SyntaxKind.InterfaceDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.EnumDeclaration);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeMethod(ctx, descriptor, forbiddenNames),
            SyntaxKind.MethodDeclaration);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeLocalFunction(ctx, descriptor, forbiddenNames),
            SyntaxKind.LocalFunctionStatement);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeProperty(ctx, descriptor, forbiddenNames, options),
            SyntaxKind.PropertyDeclaration);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeField(ctx, descriptor, forbiddenNames, options),
            SyntaxKind.FieldDeclaration);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeEvent(ctx, descriptor, forbiddenNames),
            SyntaxKind.EventDeclaration,
            SyntaxKind.EventFieldDeclaration);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeNamespace(ctx, descriptor, forbiddenNames),
            SyntaxKind.NamespaceDeclaration,
            SyntaxKind.FileScopedNamespaceDeclaration);
    }

    private static void AnalyzeNamedType(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        HashSet<string> forbiddenNames)
    {
        switch (ctx.Node)
        {
            case RecordDeclarationSyntax recordDeclaration:
                ReportIfMeaningless(ctx, descriptor, recordDeclaration.Identifier, recordDeclaration.Identifier.ValueText, forbiddenNames);
                break;

            case InterfaceDeclarationSyntax interfaceDeclaration:
                ReportIfMeaningless(
                    ctx,
                    descriptor,
                    interfaceDeclaration.Identifier,
                    interfaceDeclaration.Identifier.ValueText,
                    forbiddenNames,
                    ignoreInterfacePrefix: true);
                break;

            case BaseTypeDeclarationSyntax typeDeclaration:
                ReportIfMeaningless(ctx, descriptor, typeDeclaration.Identifier, typeDeclaration.Identifier.ValueText, forbiddenNames);
                break;
        }
    }

    private static void AnalyzeMethod(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        HashSet<string> forbiddenNames)
    {
        var methodDeclaration = (MethodDeclarationSyntax)ctx.Node;
        ReportIfMeaningless(ctx, descriptor, methodDeclaration.Identifier, methodDeclaration.Identifier.ValueText, forbiddenNames);
    }

    private static void AnalyzeLocalFunction(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        HashSet<string> forbiddenNames)
    {
        var localFunction = (LocalFunctionStatementSyntax)ctx.Node;
        ReportIfMeaningless(ctx, descriptor, localFunction.Identifier, localFunction.Identifier.ValueText, forbiddenNames);
    }

    private static void AnalyzeProperty(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        HashSet<string> forbiddenNames,
        MeaninglessSymbolNameRuleOptions options)
    {
        if (!options.AnalyzeProperties)
            return;

        var propertyDeclaration = (PropertyDeclarationSyntax)ctx.Node;
        ReportIfMeaningless(ctx, descriptor, propertyDeclaration.Identifier, propertyDeclaration.Identifier.ValueText, forbiddenNames);
    }

    private static void AnalyzeField(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        HashSet<string> forbiddenNames,
        MeaninglessSymbolNameRuleOptions options)
    {
        if (!options.AnalyzeFields)
            return;

        var fieldDeclaration = (FieldDeclarationSyntax)ctx.Node;
        foreach (var identifier in fieldDeclaration.Declaration.Variables.Select(variable => variable.Identifier))
            ReportIfMeaningless(ctx, descriptor, identifier, identifier.ValueText, forbiddenNames);
    }

    private static void AnalyzeEvent(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        HashSet<string> forbiddenNames)
    {
        switch (ctx.Node)
        {
            case EventDeclarationSyntax eventDeclaration:
                ReportIfMeaningless(ctx, descriptor, eventDeclaration.Identifier, eventDeclaration.Identifier.ValueText, forbiddenNames);
                break;

            case EventFieldDeclarationSyntax eventFieldDeclaration:
                foreach (var identifier in eventFieldDeclaration.Declaration.Variables.Select(variable => variable.Identifier))
                    ReportIfMeaningless(ctx, descriptor, identifier, identifier.ValueText, forbiddenNames);
                break;
        }
    }

    private static void AnalyzeNamespace(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        HashSet<string> forbiddenNames)
    {
        switch (ctx.Node)
        {
            case NamespaceDeclarationSyntax namespaceDeclaration:
                ReportNamespaceIfMeaningless(ctx, descriptor, namespaceDeclaration.Name, forbiddenNames);
                break;

            case FileScopedNamespaceDeclarationSyntax fileScopedNamespaceDeclaration:
                ReportNamespaceIfMeaningless(ctx, descriptor, fileScopedNamespaceDeclaration.Name, forbiddenNames);
                break;
        }
    }

    private static void ReportNamespaceIfMeaningless(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        NameSyntax namespaceName,
        HashSet<string> forbiddenNames)
    {
        var namespaceText = namespaceName.ToString();
        if (!MeaninglessNameRuleSupport.IsMeaningless(namespaceText, allowLoopCounters: false, forbiddenNames))
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(descriptor, namespaceName.GetLocation(), namespaceText));
    }

    private static void ReportIfMeaningless(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        SyntaxToken identifier,
        string name,
        HashSet<string> forbiddenNames,
        bool ignoreInterfacePrefix = false)
    {
        if (!MeaninglessNameRuleSupport.IsMeaningless(name, allowLoopCounters: false, forbiddenNames, ignoreInterfacePrefix))
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(descriptor, identifier.GetLocation(), name));
    }
}
