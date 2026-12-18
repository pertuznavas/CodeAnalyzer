using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R023 – Los tipos vacíos que heredan o implementan contratos
/// deben declararse con ';' en lugar de '{{ }}'.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EmptyInheritedTypeShouldUseSemicolonRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R023;
    public override string Title => "El tipo vacío debe declararse con ';'";
    public override string MessageFormat => "El {0} '{1}' está vacío y tiene herencia o contratos; debe declararse con ';' en lugar de '{{ }}'.";
    public override string Description => "Cuando un class, interface, struct o record está vacío pero hereda o implementa contratos, debe declararse con ';' en lugar de usar un cuerpo vacío.";
    public override string Category => "Convención";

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

        if (UsesSemicolonSyntax(classDeclaration))
            return;

        if (classDeclaration.Members.Count > 0)
            return;

        if (HasPrimaryConstructorParameters(classDeclaration))
            return;

        if (!HasBaseTypes(classDeclaration.BaseList))
            return;

        if (!HasExplicitBody(classDeclaration))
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
        if (UsesSemicolonSyntax(interfaceDeclaration))
            return;

        if (interfaceDeclaration.Members.Count > 0)
            return;

        if (!HasBaseTypes(interfaceDeclaration.BaseList))
            return;

        if (!HasExplicitBody(interfaceDeclaration))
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
        if (UsesSemicolonSyntax(structDeclaration))
            return;

        if (structDeclaration.Members.Count > 0)
            return;

        if (HasPrimaryConstructorParameters(structDeclaration))
            return;

        if (!HasBaseTypes(structDeclaration.BaseList))
            return;

        if (!HasExplicitBody(structDeclaration))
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
        if (UsesSemicolonSyntax(recordDeclaration))
            return;

        if (recordDeclaration.Members.Count > 0)
            return;

        // Un record posicional no se considera vacío.
        if (recordDeclaration.ParameterList is not null &&
            recordDeclaration.ParameterList.Parameters.Count > 0)
            return;

        if (!HasBaseTypes(recordDeclaration.BaseList))
            return;

        if (!HasExplicitBody(recordDeclaration))
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            recordDeclaration.Identifier.GetLocation(),
            GetRecordKindText(recordDeclaration),
            recordDeclaration.Identifier.ValueText));
    }
    /// <summary>
    /// Caso 1: Roslyn reconoce correctamente el SemicolonToken (records, clases C#12+).
    /// Caso 2: Fallback — si no hay OpenBrace, el tipo ya no tiene cuerpo '{ }';
    ///        puede ser sintaxis ';' o declaración incompleta (en ambos casos no reportar).
    /// </summary>
    /// <param name="declaration"></param>
    /// <returns></returns> 
    private static bool UsesSemicolonSyntax(TypeDeclarationSyntax declaration)
        => declaration.SemicolonToken.IsKind(SyntaxKind.SemicolonToken)
           || declaration.OpenBraceToken.IsMissing;

    private static bool HasExplicitBody(TypeDeclarationSyntax declaration)
        => !declaration.OpenBraceToken.IsMissing &&
           !declaration.CloseBraceToken.IsMissing;

    private static bool HasBaseTypes(BaseListSyntax? baseList)
        => baseList is not null && baseList.Types.Count > 0;

    private static bool HasPrimaryConstructorParameters(ClassDeclarationSyntax declaration)
        => declaration.ParameterList is not null &&
           declaration.ParameterList.Parameters.Count > 0;

    private static bool HasPrimaryConstructorParameters(StructDeclarationSyntax declaration)
        => declaration.ParameterList is not null &&
           declaration.ParameterList.Parameters.Count > 0;

    private static string GetRecordKindText(RecordDeclarationSyntax declaration)
        => declaration.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword)
            ? "record struct"
            : "record";
}
