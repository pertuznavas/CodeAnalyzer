using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R024 – No se permiten tipos vacíos que no hereden ni implementen nada.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UselessEmptyTypeRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R024;
    public override string Title => "Tipo vacío sin utilidad";
    public override string MessageFormat => "El {0} '{1}' está vacío y no hereda ni implementa nada; debe eliminarse.";
    public override string Description => "Un class, interface, struct o record vacío que no hereda ni implementa nada no aporta comportamiento ni contrato y debe eliminarse.";
    public override string Category => "Arquitectura";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeNode(ctx, descriptor),
            SyntaxKind.ClassDeclaration,
            SyntaxKind.InterfaceDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.RecordDeclaration,
            SyntaxKind.RecordStructDeclaration);
    }

    private static void AnalyzeNode(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        switch (ctx.Node)
        {
            // RecordDeclarationSyntax debe ir ANTES de ClassDeclarationSyntax porque en algunas
            // versiones de Roslyn hereda de ClassDeclarationSyntax y el switch lo capturaría
            // como clase antes de llegar al caso de record.
            case RecordDeclarationSyntax recordDeclaration:
                AnalyzeRecord(descriptor, recordDeclaration, ctx);
                return;

            case ClassDeclarationSyntax classDeclaration:
                AnalyzeClass(descriptor, classDeclaration, ctx);
                return;

            case InterfaceDeclarationSyntax interfaceDeclaration:
                AnalyzeInterface(descriptor, interfaceDeclaration, ctx);
                return;

            case StructDeclarationSyntax structDeclaration:
                AnalyzeStruct(descriptor, structDeclaration, ctx);
                return;
        }
    }

    private static void AnalyzeClass(
        DiagnosticDescriptor descriptor,
        ClassDeclarationSyntax classDeclaration,
        SyntaxNodeAnalysisContext ctx)
    {
        // Guardia de seguridad: si Roslyn enruta un record aquí (por herencia de
        // ClassDeclarationSyntax), lo ignoramos; AnalyzeRecord lo maneja.
        if (classDeclaration.IsKind(SyntaxKind.RecordDeclaration) ||
            classDeclaration.IsKind(SyntaxKind.RecordStructDeclaration))
            return;

        if (classDeclaration.Members.Count > 0)
            return;

        if (HasPrimaryConstructorParameters(classDeclaration))
            return;

        if (HasBaseTypes(classDeclaration.BaseList))
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            classDeclaration.Identifier.GetLocation(),
            "clase",
            classDeclaration.Identifier.ValueText));
    }

    private static void AnalyzeInterface(
        DiagnosticDescriptor descriptor,
        InterfaceDeclarationSyntax interfaceDeclaration,
        SyntaxNodeAnalysisContext ctx)
    {
        if (interfaceDeclaration.Members.Count > 0)
            return;

        if (HasBaseTypes(interfaceDeclaration.BaseList))
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            interfaceDeclaration.Identifier.GetLocation(),
            "interfaz",
            interfaceDeclaration.Identifier.ValueText));
    }

    private static void AnalyzeStruct(
        DiagnosticDescriptor descriptor,
        StructDeclarationSyntax structDeclaration,
        SyntaxNodeAnalysisContext ctx)
    {
        if (structDeclaration.Members.Count > 0)
            return;

        if (HasPrimaryConstructorParameters(structDeclaration))
            return;

        if (HasBaseTypes(structDeclaration.BaseList))
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            structDeclaration.Identifier.GetLocation(),
            "struct",
            structDeclaration.Identifier.ValueText));
    }

    private static void AnalyzeRecord(
        DiagnosticDescriptor descriptor,
        RecordDeclarationSyntax recordDeclaration,
        SyntaxNodeAnalysisContext ctx)
    {
        if (recordDeclaration.Members.Count > 0)
            return;

        // Un record posicional no está vacío.
        if (recordDeclaration.ParameterList is not null &&
            recordDeclaration.ParameterList.Parameters.Count > 0)
            return;

        if (HasBaseTypes(recordDeclaration.BaseList))
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            recordDeclaration.Identifier.GetLocation(),
            "record",
            recordDeclaration.Identifier.ValueText));
    }

    private static bool HasBaseTypes(BaseListSyntax? baseList)
        => baseList is not null && baseList.Types.Count > 0;

    private static bool HasPrimaryConstructorParameters(ClassDeclarationSyntax declaration)
        => declaration.ParameterList is not null &&
           declaration.ParameterList.Parameters.Count > 0;

    private static bool HasPrimaryConstructorParameters(StructDeclarationSyntax declaration)
        => declaration.ParameterList is not null &&
           declaration.ParameterList.Parameters.Count > 0;
}