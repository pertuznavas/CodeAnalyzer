using System.Collections.Generic;
using System.Text.Json;

namespace CodeAnalyzer.Configuration;

/// <summary>
/// Nivel de gravedad configurable para cada regla.
/// Mapea directamente a <see cref="Microsoft.CodeAnalysis.DiagnosticSeverity"/>.
/// </summary>
public enum RuleSeverity
{
    Hidden = 0,   // Silenciado, sin reporte visible
    Suggestion = 1,   // Sugerencia (bombillo azul en el IDE)
    Warning = 2,   // Advertencia (subrayado amarillo)
    Error = 3    // Error (impide compilación si TreatWarningsAsErrors)
}

/// <summary>
/// Configuración individual de una regla dentro del JSON.
/// </summary>
public sealed class RuleConfiguration
{
    /// <summary>Identificador único de la regla, ej. "R001".</summary>
    public string RuleId { get; set; } = string.Empty;

    /// <summary>Nivel de gravedad deseado para esta regla.</summary>
    public RuleSeverity Severity { get; set; } = RuleSeverity.Warning;

    /// <summary>
    /// Permite desactivar completamente la regla sin eliminarla del JSON.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Rutas incluidas SOLO para esta regla. Si se configura, la regla solo aplica
    /// dentro de estos paths y siempre queda además limitada por el ámbito global.
    /// Soporta fragmentos simples y globs.
    /// Ej: ["Modules/CarteraActiva", "Modules/AuditLog/Controllers"]
    /// </summary>
    public List<string> IncludePaths { get; set; } = [];

    /// <summary>
    /// Rutas o fragmentos de ruta excluidos SOLO para esta regla,
    /// además de los exclusiones globales.
    /// Soporta fragmentos simples y globs.
    /// Ej: ["Migrations", "Generated/Foo.cs", "Modules/*/*DependencyInjector.cs"]
    /// </summary>
    public List<string> ExcludePaths { get; set; } = [];
}

/// <summary>
/// Raíz del archivo <c>analyzer-config.json</c>.
/// </summary>
public sealed class AnalyzerSettings
{
    /// <summary>
    /// Permite apagar por completo el analizador. Si es false, ninguna regla aplica.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Gravedad por defecto cuando una regla no aparece explícitamente en el JSON.
    /// </summary>
    public RuleSeverity DefaultSeverity { get; set; } = RuleSeverity.Warning;

    /// <summary>
    /// Rutas incluidas globalmente para TODAS las reglas.
    /// Si se configura, solo se analizan archivos dentro de estos paths.
    /// Soporta fragmentos simples y globs.
    /// Ej: ["Modules/CarteraActiva", "Modules/AuditLog"]
    /// </summary>
    public List<string> IncludePaths { get; set; } = [];

    /// <summary>
    /// Fragmentos de ruta excluidos globalmente para TODAS las reglas.
    /// Soporta fragmentos simples y globs.
    /// Ej: ["Migrations", "obj/", "Generated", "Modules/**/DependencyInjector.cs"]
    /// La comparación es case-insensitive y se hace contra la ruta completa del archivo.
    /// Se puede usar separador / o \ indistintamente.
    /// </summary>
    public List<string> ExcludePaths { get; set; } = [];

    /// <summary>Lista de reglas configuradas individualmente.</summary>
    public List<RuleConfiguration> Rules { get; set; } = [];

    /// <summary>
    /// Opciones avanzadas compartidas entre varias reglas, indexadas por clave.
    /// </summary>
    public Dictionary<string, JsonElement> SharedRuleOptions { get; set; } = [];

    /// <summary>
    /// Opciones avanzadas específicas por regla, indexadas por <c>RuleId</c>.
    /// </summary>
    public Dictionary<string, JsonElement> RuleOptions { get; set; } = [];
}
