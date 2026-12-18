using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R005 – Las propiedades de fecha en DTOs de Request (carpeta Requests o
/// raíz de DTOs) deben estar decoradas con el atributo <c>[Iso8601UtcDateTime]</c>.
/// Aplica a propiedades de tipo <c>DateTimeOffset</c>, <c>DateTimeOffset?</c>,
/// <c>DateTime</c> y <c>DateTime?</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class Iso8601AttributeOnRequestDtoRule : BaseAnalyzerRule
{
    // ── Metadatos ──────────────────────────────────────────────────────────────

    public override string RuleId => RuleIds.R005;
    public override string Title => "Propiedades de fecha en Request DTO deben tener [Iso8601UtcDateTime]";
    public override string MessageFormat => "{0}";
    public override string Description =>
        "Las propiedades de tipo fecha (DateTimeOffset, DateTime) en DTOs de Request o " +
        "DTOs compartidos (Request+Response) deben decorarse con [Iso8601UtcDateTime] " +
        "para garantizar que el binding las deserialice en formato ISO 8601 UTC.";
    public override string Category => "Nomenclatura";

    // ── Nombre del atributo esperado ───────────────────────────────────────────

    private const string RequiredAttribute = "Iso8601UtcDateTime";
    private const string RequiredAttributeFull = "Iso8601UtcDateTimeAttribute";

    // ── Tipos de fecha que aplican ─────────────────────────────────────────────

    private static readonly HashSet<string> DateTypeNames = new(StringComparer.Ordinal)
    {
        "DateTime",
        "DateTimeOffset",
    };

    private static string MissingAttributeMessage(string propertyName, string className) =>
        $"La propiedad '{propertyName}' en el DTO de Request '{className}' es de tipo fecha y debe tener el atributo [Iso8601UtcDateTime].";

    private static string InvalidAttributeUsageMessage(string propertyName, string className) =>
        $"La propiedad '{propertyName}' en '{className}' usa [Iso8601UtcDateTime], pero este atributo solo está permitido en Request DTOs o DTOs compartidos de entrada/salida.";

    // ── Registro ───────────────────────────────────────────────────────────────

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeProperty(ctx, descriptor),
            SyntaxKind.PropertyDeclaration);
    }

    // ── Análisis ───────────────────────────────────────────────────────────────

    private static void AnalyzeProperty(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var property = (PropertyDeclarationSyntax)ctx.Node;
        var filePath = property.SyntaxTree.FilePath;
        var isAllowedIso8601Context = IsAllowedIso8601Context(filePath);
        var hasIso8601Attribute = HasIso8601Attribute(property);
        var className = GetContainingClassName(property);

        if (hasIso8601Attribute && !isAllowedIso8601Context)
        {
            ctx.ReportDiagnostic(Diagnostic.Create(
                descriptor,
                property.Identifier.GetLocation(),
                InvalidAttributeUsageMessage(property.Identifier.ValueText, className)));
            return;
        }

        if (!isAllowedIso8601Context)
            return;

        // Verificar que la propiedad es de tipo fecha
        if (!IsDateType(property.Type, ctx.SemanticModel))
            return;

        // Verificar que tiene el atributo [Iso8601UtcDateTime]
        if (hasIso8601Attribute)
            return;

        ctx.ReportDiagnostic(Diagnostic.Create(
            descriptor,
            property.Identifier.GetLocation(),
            MissingAttributeMessage(property.Identifier.ValueText, className)));
    }

    // ── Helpers de ruta ────────────────────────────────────────────────────────

    private static bool IsAllowedIso8601Context(string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
            return false;

        var normalized = filePath.Replace('\\', '/');

        // Debe estar dentro de Modules/.../(DTOs|Dtos)/
        var dtosInfo = TryGetDtosSegment(normalized);
        if (dtosInfo is null)
            return false;

        var afterDtos = dtosInfo.Value.AfterDtosPath;

        // Carpeta Requests -> aplica
        if (ContainsSegment(afterDtos, "Requests"))
            return true;

        // Carpeta Responses -> no aplica
        if (ContainsSegment(afterDtos, "Responses"))
            return false;

        // Raíz de DTOs/Dtos o DTO compartido en subcarpetas neutrales -> aplica
        return true;
    }

    private static (int StartIndex, string SegmentName, string AfterDtosPath)? TryGetDtosSegment(string normalizedPath)
    {
        foreach (var segmentName in new[] { "DTOs", "Dtos" })
        {
            var segmentIndex = IndexOfDirectorySegment(normalizedPath, segmentName);
            if (segmentIndex < 0)
                continue;

            var afterIndex = segmentIndex + segmentName.Length + 1;
            var afterDtosPath = afterIndex <= normalizedPath.Length
                ? normalizedPath.Substring(afterIndex)
                : string.Empty;

            return (segmentIndex, segmentName, afterDtosPath);
        }

        return null;
    }

    private static int IndexOfDirectorySegment(string normalizedPath, string segmentName)
    {
        if (normalizedPath.StartsWith(segmentName + "/", StringComparison.Ordinal))
            return 0;

        var search = "/" + segmentName + "/";
        var index = normalizedPath.IndexOf(search, StringComparison.Ordinal);
        return index >= 0 ? index + 1 : -1;
    }

    private static bool ContainsSegment(string path, string segment)
    {
        var idx = 0;
        while (true)
        {
            idx = path.IndexOf(segment, idx, StringComparison.Ordinal);
            if (idx < 0) return false;

            var before = idx == 0 || path[idx - 1] == '/';
            var after = idx + segment.Length >= path.Length
                         || path[idx + segment.Length] == '/';

            if (before && after) return true;
            idx++;
        }
    }

    private static bool HasIso8601Attribute(PropertyDeclarationSyntax property)
    {
        foreach (var attrList in property.AttributeLists)
        {
            foreach (var attr in attrList.Attributes)
            {
                var name = GetAttributeName(attr);
                if (name == RequiredAttribute || name == RequiredAttributeFull)
                    return true;
            }
        }
        return false;
    }

    private static string GetAttributeName(AttributeSyntax attr)
    {
        return attr.Name switch
        {
            IdentifierNameSyntax id => id.Identifier.ValueText,
            QualifiedNameSyntax qn => qn.Right.Identifier.ValueText,
            AliasQualifiedNameSyntax aliasQualified => aliasQualified.Name.Identifier.ValueText,
            _ => string.Empty,
        };
    }

    // ── Helpers de tipo ────────────────────────────────────────────────────────

    /// <summary>
    /// Devuelve true si el tipo de la propiedad es DateTime o DateTimeOffset
    /// (incluyendo versiones nullable).
    /// </summary>
    private static bool IsDateType(TypeSyntax typeSyntax, SemanticModel model)
    {
        // Desenvuelve el nullable: DateTimeOffset? → DateTimeOffset
        var unwrapped = typeSyntax is NullableTypeSyntax nullable
            ? nullable.ElementType
            : typeSyntax;

        var typeInfo = model.GetTypeInfo(unwrapped);
        var type = typeInfo.Type;

        if (type is null || type.Kind == SymbolKind.ErrorType)
        {
            // Fallback por nombre cuando el modelo semántico no resuelve
            return DateTypeNames.Contains(GetSimpleName(unwrapped));
        }

        return DateTypeNames.Contains(type.MetadataName)
               && type.ContainingNamespace?.ToDisplayString() == "System";
    }

    private static string GetSimpleName(TypeSyntax type) => type switch
    {
        IdentifierNameSyntax id => id.Identifier.ValueText,
        QualifiedNameSyntax qn => qn.Right.Identifier.ValueText,
        _ => string.Empty,
    };

    // ── Helpers de clase contenedora ───────────────────────────────────────────

    private static string GetContainingClassName(SyntaxNode node)
    {
        var parent = node.Parent;
        while (parent is not null)
        {
            if (parent is ClassDeclarationSyntax cls)
                return cls.Identifier.ValueText;
            parent = parent.Parent;
        }
        return "<unknown>";
    }
}
