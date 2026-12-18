using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System;
using System.IO;
using System.Linq;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R012 – El archivo debe tener el mismo nombre de la clase.
/// Para clases parciales:
/// - archivo principal: NombreClase.cs
/// - archivo secundario: NombreClase.Subparte.cs
/// Además, si existe un archivo secundario partial, debe existir la clase principal
/// en NombreClase.cs.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ClassFileNameMustMatchClassRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R012;
    public override string Title => "El nombre del archivo debe coincidir con el nombre de la clase";
    public override string MessageFormat => "{0}";
    public override string Description => "Todas las clases deben estar en un archivo con el mismo nombre. Las clases parciales deben estar en NombreClase.cs o NombreClase.Subparte.cs, y toda parte secundaria debe tener su archivo principal correspondiente.";
    public override string Category => "Convención";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeClass(ctx, descriptor),
            SyntaxKind.ClassDeclaration);
    }

    private static void AnalyzeClass(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var classDeclaration = (ClassDeclarationSyntax)ctx.Node;

        if (classDeclaration.Parent is not NamespaceDeclarationSyntax
            && classDeclaration.Parent is not FileScopedNamespaceDeclarationSyntax
            && classDeclaration.Parent is not CompilationUnitSyntax)
        {
            return;
        }

        var classSymbol = ctx.SemanticModel.GetDeclaredSymbol(classDeclaration, ctx.CancellationToken);
        if (classSymbol is null)
            return;

        var filePath = classDeclaration.SyntaxTree.FilePath;
        if (string.IsNullOrWhiteSpace(filePath))
            return;

        var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(filePath);
        if (string.IsNullOrWhiteSpace(fileNameWithoutExtension))
            return;

        if (classDeclaration.Modifiers.Any(SyntaxKind.PartialKeyword))
        {
            AnalyzePartialClass(ctx, descriptor, classDeclaration, classSymbol, fileNameWithoutExtension);
            return;
        }

        AnalyzeRegularClass(ctx, descriptor, classDeclaration, classSymbol, fileNameWithoutExtension);
    }

    private static void AnalyzeRegularClass(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        ClassDeclarationSyntax classDeclaration,
        INamedTypeSymbol classSymbol,
        string fileNameWithoutExtension)
    {
        if (string.Equals(fileNameWithoutExtension, classSymbol.Name, StringComparison.Ordinal))
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            classDeclaration.Identifier.GetLocation(),
            string.Format(
                "La clase '{0}' debe estar en el archivo '{0}.cs'.",
                classSymbol.Name)));
    }

    private static void AnalyzePartialClass(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        ClassDeclarationSyntax classDeclaration,
        INamedTypeSymbol classSymbol,
        string fileNameWithoutExtension)
    {
        var className = classSymbol.Name;

        if (string.Equals(fileNameWithoutExtension, className, StringComparison.Ordinal))
            return;

        if (!IsValidPartialSecondaryFileName(fileNameWithoutExtension, className))
        {
            ctx.ReportDiagnostic(CreateDiagnostic(
                descriptor,
                classDeclaration.Identifier.GetLocation(),
                string.Format(
                    "La clase partial '{0}' debe estar en '{0}.cs' o en un archivo con formato '{0}.Subparte.cs'.",
                    className)));
            return;
        }

        if (!HasMainPartialDeclarationFile(classSymbol, className))
        {
            ctx.ReportDiagnostic(CreateDiagnostic(
                descriptor,
                classDeclaration.Identifier.GetLocation(),
                string.Format(
                    "La clase partial '{0}' tiene una parte secundaria en '{1}.cs', pero no existe su archivo principal '{0}.cs'.",
                    className,
                    fileNameWithoutExtension)));
        }
    }

    private static bool IsValidPartialSecondaryFileName(string fileNameWithoutExtension, string className)
    {
        if (!fileNameWithoutExtension.StartsWith(className + ".", StringComparison.Ordinal))
            return false;

        if (fileNameWithoutExtension.Length <= className.Length + 1)
            return false;

        var suffix = fileNameWithoutExtension.Substring(className.Length + 1);

        if (string.IsNullOrWhiteSpace(suffix))
            return false;

        if (suffix.StartsWith(".", StringComparison.Ordinal))
            return false;

        if (suffix.EndsWith(".", StringComparison.Ordinal))
            return false;

        var parts = suffix.Split(['.'], StringSplitOptions.None);

        if (parts.Length == 0)
            return false;

        if(parts.Any(string.IsNullOrEmpty))
            return false;

        return true;
    }

    private static bool HasMainPartialDeclarationFile(INamedTypeSymbol classSymbol, string className)
    {
        foreach (var syntaxReference in classSymbol.DeclaringSyntaxReferences)
        {
            var declaration = syntaxReference.GetSyntax() as ClassDeclarationSyntax;
            if (declaration is null)
                continue;

            if (!declaration.Modifiers.Any(SyntaxKind.PartialKeyword))
                continue;

            var declarationFilePath = declaration.SyntaxTree.FilePath;
            if (string.IsNullOrWhiteSpace(declarationFilePath))
                continue;

            var declarationFileNameWithoutExtension = Path.GetFileNameWithoutExtension(declarationFilePath);

            if (string.Equals(declarationFileNameWithoutExtension, className, StringComparison.Ordinal))
                return true;
        }

        return false;
    }
}