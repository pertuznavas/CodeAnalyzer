using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using System;
using System.IO;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R020 – En DTOs y Domain solo se debe usar List, no arrays.
/// Aplica a propiedades y campos ubicados en directorios DTOs o Domain.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DtosAndDomainsMustUseListInsteadOfArrayRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R020;
    public override string Title => "En DTOs y Domain se debe usar List en lugar de arrays";
    public override string MessageFormat => "{0}";
    public override string Description => "En DTOs y objetos de Domain no se deben usar arrays ([]). Debe usarse List<T> para colecciones.";
    public override string Category => "Arquitectura";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeProperty(ctx, descriptor),
            SyntaxKind.PropertyDeclaration);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeField(ctx, descriptor),
            SyntaxKind.FieldDeclaration);
    }

    private static void AnalyzeProperty(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var property = (PropertyDeclarationSyntax)ctx.Node;
        if (!IsInsideDtosOrDomainDirectory(property.SyntaxTree.FilePath))
            return;

        if (!IsArrayType(property.Type))
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            GetRankSpecifiersLocation(property.Type),
            string.Format(
                "La propiedad '{0}' en DTOs o Domain no debe usar arrays. Debe usar List<T>.",
                property.Identifier.ValueText)));
    }

    private static void AnalyzeField(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var field = (FieldDeclarationSyntax)ctx.Node;
        if (!IsInsideDtosOrDomainDirectory(field.SyntaxTree.FilePath))
            return;

        if (!IsArrayType(field.Declaration.Type))
            return;

        var firstVariable = field.Declaration.Variables.FirstOrDefault();
        if (firstVariable is null)
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            GetRankSpecifiersLocation(field.Declaration.Type),
            string.Format(
                "El campo '{0}' en DTOs o Domain no debe usar arrays. Debe usar List<T>.",
                firstVariable.Identifier.ValueText)));
    }

    /// <summary>
    /// Ubica el diagnóstico sobre los corchetes (<c>[]</c>, <c>[][]</c>), que es la parte a cambiar.
    /// </summary>
    private static Location GetRankSpecifiersLocation(TypeSyntax typeSyntax)
    {
        var arrayType = (ArrayTypeSyntax)typeSyntax;
        var span = TextSpan.FromBounds(arrayType.RankSpecifiers[0].SpanStart, arrayType.Span.End);

        return Location.Create(arrayType.SyntaxTree, span);
    }

    private static bool IsArrayType(TypeSyntax typeSyntax)
    {
        return typeSyntax is ArrayTypeSyntax;
    }

    private static bool IsInsideDtosOrDomainDirectory(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return false;

        var separator = Path.DirectorySeparatorChar.ToString();
        var altSeparator = Path.AltDirectorySeparatorChar.ToString();

        return filePath.IndexOf(separator + "DTOs" + separator, StringComparison.OrdinalIgnoreCase) >= 0
            || filePath.IndexOf(altSeparator + "DTOs" + altSeparator, StringComparison.OrdinalIgnoreCase) >= 0
            || filePath.IndexOf(separator + "Domains" + separator, StringComparison.OrdinalIgnoreCase) >= 0
            || filePath.IndexOf(altSeparator + "Domains" + altSeparator, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}