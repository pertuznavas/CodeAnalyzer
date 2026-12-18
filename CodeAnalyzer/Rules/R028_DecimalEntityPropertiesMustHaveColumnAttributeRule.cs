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
/// R028 – Las propiedades decimal en entidades de BD deben declarar un atributo de columna monetaria/decimal.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DecimalEntityPropertiesMustHaveColumnAttributeRule : BaseAnalyzerRule
{
    private static readonly string[] AllowedAttributeNames =
    [
        "MoneyColumn",
        "MoneyColumnAttribute",
        "MoneyOrPercenatageColumn",
        "MoneyOrPercenatageColumnAttribute",
        "PercentageColumn",
        "PercentageColumnAttribute",
        "DecimalColumn",
        "DecimalColumnAttribute",
    ];

    public override string RuleId => RuleIds.R028;
    public override string Title => "Propiedad decimal en entidad sin atributo de columna";
    public override string MessageFormat => "La propiedad decimal '{0}' en la entidad '{1}' debe tener [MoneyColumn], [MoneyOrPercenatageColumn], [PercentageColumn] o [DecimalColumn].";
    public override string Description =>
        "Toda propiedad decimal o decimal? en una entidad ubicada bajo Entities/ y que herede de EntityBase " +
        "directa o indirectamente debe especificar si representa dinero, porcentaje o decimal genérico " +
        "mediante [MoneyColumn], [MoneyOrPercenatageColumn], [PercentageColumn] o [DecimalColumn].";
    public override string Category => "Arquitectura";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeProperty(ctx, descriptor),
            SyntaxKind.PropertyDeclaration);
    }

    private static void AnalyzeProperty(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var property = (PropertyDeclarationSyntax)ctx.Node;
        if (!IsInsideEntitiesDirectory(property.SyntaxTree.FilePath))
            return;

        if (!IsDecimalType(property.Type, ctx.SemanticModel, ctx.CancellationToken))
            return;

        if (HasNotMappedAttribute(property))
            return;

        if (HasAllowedColumnAttribute(property))
            return;

        if (property.Parent is not ClassDeclarationSyntax classDeclaration)
            return;

        var classSymbol = ctx.SemanticModel.GetDeclaredSymbol(classDeclaration, ctx.CancellationToken);
        if (classSymbol is null || !InheritsFromEntityBase(classSymbol, classDeclaration))
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            property.Identifier.GetLocation(),
            property.Identifier.ValueText,
            classSymbol.Name));
    }

    private static bool IsInsideEntitiesDirectory(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return false;

        return ContainsDirectorySegment(filePath!, "Entities");
    }

    private static bool ContainsDirectorySegment(string filePath, string folderName)
    {
        var separator = Path.DirectorySeparatorChar.ToString();
        var altSeparator = Path.AltDirectorySeparatorChar.ToString();

        return filePath.StartsWith(folderName + separator, StringComparison.OrdinalIgnoreCase)
            || filePath.StartsWith(folderName + altSeparator, StringComparison.OrdinalIgnoreCase)
            || filePath.IndexOf(separator + folderName + separator, StringComparison.OrdinalIgnoreCase) >= 0
            || filePath.IndexOf(altSeparator + folderName + altSeparator, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool IsDecimalType(
        TypeSyntax typeSyntax,
        SemanticModel semanticModel,
        System.Threading.CancellationToken cancellationToken)
    {
        var type = semanticModel.GetTypeInfo(typeSyntax, cancellationToken).Type;
        if (type is not null)
            return IsDecimalType(type);

        return typeSyntax switch
        {
            PredefinedTypeSyntax predefined => predefined.Keyword.IsKind(SyntaxKind.DecimalKeyword),
            NullableTypeSyntax nullable => nullable.ElementType is PredefinedTypeSyntax predefined
                && predefined.Keyword.IsKind(SyntaxKind.DecimalKeyword),
            _ => false
        };
    }

    private static bool IsDecimalType(ITypeSymbol type) =>
        type.SpecialType == SpecialType.System_Decimal
        || type is INamedTypeSymbol namedType
           && namedType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
           && namedType.TypeArguments.Length == 1
           && namedType.TypeArguments[0].SpecialType == SpecialType.System_Decimal;

    private static bool HasAllowedColumnAttribute(PropertyDeclarationSyntax property) =>
        property.AttributeLists
            .SelectMany(list => list.Attributes)
            .Select(GetAttributeName)
            .Any(name => AllowedAttributeNames.Contains(name, StringComparer.Ordinal));

    private static bool HasNotMappedAttribute(PropertyDeclarationSyntax property) =>
        property.AttributeLists
            .SelectMany(list => list.Attributes)
            .Select(GetAttributeName)
            .Any(name => name is "NotMapped" or "NotMappedAttribute");

    private static string GetAttributeName(AttributeSyntax attribute) =>
        attribute.Name switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
            AliasQualifiedNameSyntax aliasQualified => aliasQualified.Name.Identifier.ValueText,
            _ => string.Empty
        };

    private static bool InheritsFromEntityBase(INamedTypeSymbol classSymbol, ClassDeclarationSyntax classDeclaration)
    {
        for (var current = classSymbol.BaseType; current is not null; current = current.BaseType)
        {
            if (current.Name == "EntityBase" || current.OriginalDefinition.Name == "EntityBase")
                return true;
        }

        return HasSyntacticDirectEntityBaseInheritance(classDeclaration);
    }

    private static bool HasSyntacticDirectEntityBaseInheritance(ClassDeclarationSyntax classDeclaration)
    {
        if (classDeclaration.BaseList is null || classDeclaration.BaseList.Types.Count == 0)
            return false;

        return classDeclaration.BaseList.Types
            .Select(baseType => GetRightmostIdentifier(baseType.Type))
            .Any(name => name == "EntityBase");
    }

    private static string? GetRightmostIdentifier(TypeSyntax typeSyntax) =>
        typeSyntax switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            GenericNameSyntax generic => generic.Identifier.ValueText,
            QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
            AliasQualifiedNameSyntax aliasQualified => aliasQualified.Name.Identifier.ValueText,
            _ => null
        };
}
