using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R011 – Los tipos ubicados dentro de un directorio DTOs deben heredar
/// directa o indirectamente de Backend.Config.Entities.Bases.DtoBase.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DtoMustInheritFromDtoBaseRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R011;
    public override string Title => "DTO sin herencia de DtoBase";
    public override string MessageFormat => "El tipo '{0}' ubicado en un directorio DTOs debe heredar de DtoBase.";
    public override string Description => "Todo tipo ubicado dentro de un directorio DTOs debe heredar directa o indirectamente de DtoBase.";
    public override string Category => "Arquitectura";

    private const string DtoBaseMetadataName = "Backend.Config.Entities.Bases.DtoBase";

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
        var filePath = ctx.Node.SyntaxTree.FilePath;

        if (!IsInsideDtosDirectory(filePath))
            return;

        var symbol = ctx.SemanticModel.GetDeclaredSymbol(classDeclaration, ctx.CancellationToken);
        if (symbol is null)
            return;

        var dtoBaseSymbol = ctx.SemanticModel.Compilation.GetTypeByMetadataName(DtoBaseMetadataName);
        if (dtoBaseSymbol is not null && InheritsFrom(symbol, dtoBaseSymbol))
            return;

        if (dtoBaseSymbol is null && HasSyntacticDtoBaseInheritance(classDeclaration))
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            classDeclaration.Identifier.GetLocation(),
            symbol.Name));
    }

    private static bool IsInsideDtosDirectory(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return false;

        return ContainsDirectorySegment(filePath, "DTOs")
            || ContainsDirectorySegment(filePath, "Dtos");
    }

    private static bool ContainsDirectorySegment(string? filePath, string folderName)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return false;

        return filePath.Contains($"{System.IO.Path.DirectorySeparatorChar}{folderName}{System.IO.Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
            || filePath.Contains($"{System.IO.Path.AltDirectorySeparatorChar}{folderName}{System.IO.Path.AltDirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasSyntacticDtoBaseInheritance(ClassDeclarationSyntax classDeclaration)
    {
        if (classDeclaration.BaseList is null)
            return false;

        foreach (var baseType in classDeclaration.BaseList.Types)
        {
            var typeName = baseType.Type switch
            {
                IdentifierNameSyntax identifierName => identifierName.Identifier.ValueText,
                GenericNameSyntax genericName => genericName.Identifier.ValueText,
                QualifiedNameSyntax qualifiedName => qualifiedName.Right.Identifier.ValueText,
                AliasQualifiedNameSyntax aliasQualifiedName => aliasQualifiedName.Name.Identifier.ValueText,
                _ => null
            };

            if (string.Equals(typeName, "DtoBase", StringComparison.Ordinal)
                || string.Equals(typeName, "AuditableDtoBase", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool InheritsFrom(INamedTypeSymbol typeSymbol, INamedTypeSymbol baseTypeSymbol)
    {
        var current = typeSymbol.BaseType;

        while (current is not null)
        {
            if (SymbolEqualityComparer.Default.Equals(current, baseTypeSymbol))
                return true;

            current = current.BaseType;
        }

        return false;
    }
}
