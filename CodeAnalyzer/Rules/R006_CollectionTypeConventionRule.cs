using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System;
using System.Collections.Generic;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R006 – Impone el tipo de colección correcto según la capa:
/// <list type="bullet">
///   <item><c>Modules/.../DTOs/</c>    → usar <b>List&lt;T&gt;</b></item>
///   <item><c>Modules/.../Domain/</c>  → usar <b>List&lt;T&gt;</b></item>
///   <item><c>Modules/.../Entities/</c>→ usar <b>ICollection&lt;T&gt;</b></item>
/// </list>
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CollectionTypeConventionRule : BaseAnalyzerRule
{
    // ── Metadatos ──────────────────────────────────────────────────────────────

    public override string RuleId => RuleIds.R006;
    public override string Title => "Tipo de colección incorrecto para la capa";
    public override string MessageFormat => "En la capa '{0}' se debe usar '{1}' en lugar de '{2}' para colecciones.";
    public override string Description =>
        "Por convención, DTOs y Domain usan List<T> (serialización simple y predecible), " +
        "mientras que Entities usan ICollection<T> (permite lazy loading de EF Core y " +
        "desacopla la implementación).";
    public override string Category => "Diseño";

    // ── Colecciones prohibidas en DTOs/Domain (se debe usar List<T>) ──────────

    private static readonly HashSet<string> ForbiddenInListLayer = new(StringComparer.Ordinal)
    {
        "ICollection",
        "IEnumerable",
        "IList",
        "IReadOnlyList",
        "IReadOnlyCollection",
        "ISet",
        "HashSet",
        "Collection",
        "ObservableCollection",
    };

    // ── Colecciones prohibidas en Entities (se debe usar ICollection<T>) ──────

    private static readonly HashSet<string> ForbiddenInEntityLayer = new(StringComparer.Ordinal)
    {
        "List",
        "IEnumerable",
        "IList",
        "IReadOnlyList",
        "IReadOnlyCollection",
        "ISet",
        "HashSet",
        "Collection",
        "ObservableCollection",
    };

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
        if (string.IsNullOrEmpty(filePath))
            return;

        var layer = ResolveLayer(filePath);
        if (layer is null)
            return;

        // Extraer el nombre del tipo genérico de la propiedad (ej. "ICollection" de ICollection<User>)
        var collectionName = ExtractGenericTypeName(property.Type);
        if (collectionName is null)
            return; // No es un tipo genérico → ignorar

        // Arrays: T[] siempre se reportan en ambas capas
        if (property.Type is ArrayTypeSyntax)
        {
            ctx.ReportDiagnostic(Diagnostic.Create(descriptor,
                property.Type.GetLocation(),
                layer.Name, layer.Required, "T[]"));
            return;
        }

        switch (layer.Kind)
        {
            case LayerKind.ListLayer when ForbiddenInListLayer.Contains(collectionName):
            case LayerKind.EntityLayer when ForbiddenInEntityLayer.Contains(collectionName):
                ctx.ReportDiagnostic(Diagnostic.Create(descriptor,
                    property.Type.GetLocation(),
                    layer.Name, layer.Required, collectionName));
                break;
        }
    }

    // ── Resolución de capa ─────────────────────────────────────────────────────

    private static LayerInfo? ResolveLayer(string filePath)
    {
        var normalized = filePath.Replace('\\', '/');

        // Debe pasar por Modules/
        if (!ContainsSegment(normalized, "Modules"))
            return null;

        // Buscar la capa por segmento de carpeta después de Modules/
        var afterModulos = normalized.Substring(
            normalized.IndexOf("Modules", StringComparison.Ordinal));

        if (ContainsSegmentAfterModulo(afterModulos, "DTOs"))
            return new LayerInfo(LayerKind.ListLayer, "DTOs", "List<T>");

        if (ContainsSegmentAfterModulo(afterModulos, "Domain")
         || ContainsSegmentAfterModulo(afterModulos, "Domains"))
            return new LayerInfo(LayerKind.ListLayer, "Domain", "List<T>");

        if (ContainsSegmentAfterModulo(afterModulos, "Entities")
         || ContainsSegmentAfterModulo(afterModulos, "Entity"))
            return new LayerInfo(LayerKind.EntityLayer, "Entities", "ICollection<T>");

        return null;
    }

    /// <summary>
    /// Verifica que el segmento exista en la ruta DESPUÉS del nombre del módulo
    /// (es decir, después del segundo segmento de "Modules/{NombreModulo}/").
    /// Esto evita falsos positivos si el propio módulo se llama "Entities".
    /// </summary>
    private static bool ContainsSegmentAfterModulo(string afterModulos, string segment)
    {
        // afterModulos comienza en "Modules/..."
        // Saltamos "Modules/{NombreModulo}/" para buscar a partir de ahí
        var firstSlash = afterModulos.IndexOf('/', 0);
        if (firstSlash < 0) return false;
        var secondSlash = afterModulos.IndexOf('/', firstSlash + 1);
        if (secondSlash < 0) return false;

        var afterModule = afterModulos.Substring(secondSlash);
        return ContainsSegment(afterModule, segment);
    }

    // ── Extracción del nombre de tipo genérico ─────────────────────────────────

    /// <summary>
    /// Devuelve el nombre base del tipo si es genérico (ej. "ICollection" de
    /// <c>ICollection&lt;User&gt;</c>), o null si no es un tipo genérico.
    /// </summary>
    private static string? ExtractGenericTypeName(TypeSyntax type)
    {
        // Desenvuelve nullable: ICollection<User>? → ICollection<User>
        if (type is NullableTypeSyntax nullable)
            type = nullable.ElementType;

        return type switch
        {
            GenericNameSyntax generic => generic.Identifier.ValueText,
            QualifiedNameSyntax { Right: GenericNameSyntax g } => g.Identifier.ValueText,
            ArrayTypeSyntax => "T[]",
            _ => null,
        };
    }

    // ── Helpers de ruta ────────────────────────────────────────────────────────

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

    // ── Tipos auxiliares ───────────────────────────────────────────────────────

    private enum LayerKind { ListLayer, EntityLayer }

    private sealed class LayerInfo(LayerKind kind, string name, string required)
    {
        public LayerKind Kind { get; } = kind;
        public string Name { get; } = name;
        public string Required { get; } = required;
    }
}