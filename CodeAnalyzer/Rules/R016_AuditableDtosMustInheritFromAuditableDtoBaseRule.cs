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
/// R016 – Todos los DTO ubicados en un directorio DTOs que declaren Id, CreatedAt y UpdatedAt
/// debe heredar de AuditableDtoBase o AuditableDtoBase<TId>, no solo de DtoBase.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AuditableDtosMustInheritFromAuditableDtoBaseRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R016;
    public override string Title => "DTO auditable sin herencia de AuditableDtoBase";
    public override string MessageFormat => "El DTO '{0}' declara Id, CreatedAt y UpdatedAt, y debe heredar de AuditableDtoBase.";
    public override string Description => "Todo DTO ubicado en un directorio DTOs que declare Id, CreatedAt y UpdatedAt debe heredar de AuditableDtoBase o AuditableDtoBase<TId>, y no de DtoBase.";
    public override string Category => "Arquitectura";

    private const string DtoBaseMetadataName = "Backend.Config.Entities.Bases.DtoBase";
    private const string AuditableDtoBaseMetadataName = "Backend.Config.Entities.Bases.AuditableDtoBase";
    private const string AuditableDtoBaseGenericMetadataName = "Backend.Config.Entities.Bases.AuditableDtoBase`1";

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
        var filePath = classDeclaration.SyntaxTree.FilePath;

        if (!IsInsideDtosDirectory(filePath))
            return;

        var classSymbol = ctx.SemanticModel.GetDeclaredSymbol(classDeclaration, ctx.CancellationToken);
        if (classSymbol is null)
            return;

        var compilation = ctx.SemanticModel.Compilation;
        var dtoBaseSymbol = compilation.GetTypeByMetadataName(DtoBaseMetadataName);
        var auditableDtoBaseSymbol = compilation.GetTypeByMetadataName(AuditableDtoBaseMetadataName);
        var auditableDtoBaseGenericSymbol = compilation.GetTypeByMetadataName(AuditableDtoBaseGenericMetadataName);
        var directBase = classSymbol.BaseType;

        // Si ya hereda de AuditableDtoBase, cumple.
        if (auditableDtoBaseSymbol is not null
            && auditableDtoBaseGenericSymbol is not null
            && InheritsFromAnyAuditableBase(classSymbol, auditableDtoBaseSymbol, auditableDtoBaseGenericSymbol))
            return;

        if (!DeclaresAuditableMembers(classSymbol))
            return;

        if (!CanApplyAuditableInheritanceRule(classDeclaration, directBase, dtoBaseSymbol))
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            classDeclaration.Identifier.GetLocation(),
            classSymbol.Name));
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

        var separator = Path.DirectorySeparatorChar.ToString();
        var altSeparator = Path.AltDirectorySeparatorChar.ToString();

        return filePath!.IndexOf(separator + folderName + separator, StringComparison.OrdinalIgnoreCase) >= 0
            || filePath.IndexOf(altSeparator + folderName + altSeparator, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool DeclaresAuditableMembers(INamedTypeSymbol classSymbol)
    {
        var declaredProperties = classSymbol
            .GetMembers()
            .OfType<IPropertySymbol>()
            .Where(property => SymbolEqualityComparer.Default.Equals(property.ContainingType, classSymbol))
            .ToArray();

        var hasId = declaredProperties.Any(property => property.Name == "Id");
        var hasCreatedAt = declaredProperties.Any(property => property.Name == "CreatedAt");
        var hasUpdatedAt = declaredProperties.Any(property => property.Name == "UpdatedAt");

        return hasId && hasCreatedAt && hasUpdatedAt;
    }

    private static bool InheritsFromAnyAuditableBase(
        INamedTypeSymbol classSymbol,
        INamedTypeSymbol auditableDtoBaseSymbol,
        INamedTypeSymbol auditableDtoBaseGenericSymbol)
    {
        var current = classSymbol.BaseType;

        while (current is not null)
        {
            if (auditableDtoBaseSymbol is not null
                && SymbolEqualityComparer.Default.Equals(current, auditableDtoBaseSymbol))
            {
                return true;
            }

            if (auditableDtoBaseGenericSymbol is not null
                && current.IsGenericType
                && SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, auditableDtoBaseGenericSymbol))
            {
                return true;
            }

            current = current.BaseType;
        }

        return false;
    }

    private static bool CanApplyAuditableInheritanceRule(
        ClassDeclarationSyntax classDeclaration,
        INamedTypeSymbol? directBase,
        INamedTypeSymbol? dtoBaseSymbol)
    {
        if (directBase is null || directBase.SpecialType == SpecialType.System_Object)
            return classDeclaration.BaseList is null || classDeclaration.BaseList.Types.Count == 0;

        if (dtoBaseSymbol is not null && SymbolEqualityComparer.Default.Equals(directBase, dtoBaseSymbol))
            return true;

        return HasSyntacticDirectDtoBaseInheritance(classDeclaration);
    }

    private static bool HasSyntacticDirectDtoBaseInheritance(ClassDeclarationSyntax classDeclaration)
    {
        if (classDeclaration.BaseList is null || classDeclaration.BaseList.Types.Count != 1)
            return false;

        var baseType = classDeclaration.BaseList.Types[0].Type;
        return GetRightmostIdentifier(baseType) == "DtoBase";
    }

    private static string? GetRightmostIdentifier(TypeSyntax typeSyntax)
    {
        return typeSyntax switch
        {
            IdentifierNameSyntax identifierName => identifierName.Identifier.ValueText,
            GenericNameSyntax genericName => genericName.Identifier.ValueText,
            QualifiedNameSyntax qualifiedName => qualifiedName.Right.Identifier.ValueText,
            AliasQualifiedNameSyntax aliasQualifiedName => aliasQualifiedName.Name.Identifier.ValueText,
            _ => null
        };
    }
}
