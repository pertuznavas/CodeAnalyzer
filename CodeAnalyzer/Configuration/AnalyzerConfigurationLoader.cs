using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace CodeAnalyzer.Configuration;

/// <summary>
/// Carga y cachea la configuración desde el archivo <c>analyzer-config.json</c>
/// declarado como <c>AdditionalFiles</c> en el .csproj del proyecto objetivo.
/// </summary>
public static class AnalyzerConfigurationLoader
{
    private const string ConfigFileName = "analyzer-config.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>
    /// Obtiene la configuración del analizador. Retorna defaults si el archivo
    /// no existe o tiene errores de parseo.
    /// </summary>
    public static AnalyzerSettings Load(AnalyzerOptions analyzerOptions)
    {
        var configFile = analyzerOptions.AdditionalFiles
            .FirstOrDefault(f => Path.GetFileName(f.Path)
                .Equals(ConfigFileName, StringComparison.OrdinalIgnoreCase));

        if (configFile is null)
            return new AnalyzerSettings();

        var text = configFile.GetText()?.ToString();
        if (string.IsNullOrWhiteSpace(text))
            return new AnalyzerSettings();

        try
        {
            return JsonSerializer.Deserialize<AnalyzerSettings>(text!, JsonOptions)
                   ?? new AnalyzerSettings();
        }
        catch
        {
            // Si el JSON es inválido, seguimos con defaults para no romper la compilación
            return new AnalyzerSettings();
        }
    }

    /// <summary>
    /// Resuelve el <see cref="DiagnosticSeverity"/> final para una regla concreta,
    /// respetando el override individual o cayendo al default global.
    /// </summary>
    public static DiagnosticSeverity ResolveSeverity(
        AnalyzerSettings settings,
        string ruleId)
    {
        var ruleConfig = GetRuleConfiguration(settings, ruleId);

        var severity = ruleConfig?.Severity ?? settings.DefaultSeverity;
        return MapSeverity(severity);
    }

    /// <summary>Indica si una regla está habilitada en la configuración.</summary>
    public static bool IsEnabled(AnalyzerSettings settings, string ruleId)
    {
        if (!settings.Enabled)
            return false;

        var ruleConfig = GetRuleConfiguration(settings, ruleId);

        return ruleConfig?.Enabled ?? true; // habilitada por defecto
    }

    /// <summary>
    /// Devuelve true si el archivo cae dentro del ámbito configurado para la regla,
    /// considerando primero el scope global y luego el específico de la regla.
    /// Si ambos scopes existen, el archivo debe cumplir ambos.
    /// </summary>
    public static bool IsPathInScope(AnalyzerSettings settings, string ruleId, string filePath)
    {
        var rule = GetRuleConfiguration(settings, ruleId);
        var hasGlobalScope = settings.IncludePaths?.Count > 0;
        var hasRuleScope = rule?.IncludePaths?.Count > 0;

        if (string.IsNullOrWhiteSpace(filePath))
            return !hasGlobalScope && !hasRuleScope;

        var normalized = filePath.Replace('\\', '/');
        var matchesGlobalScope = !hasGlobalScope
            || settings.IncludePaths!.Any(pattern => MatchesPattern(normalized, pattern));
        var matchesRuleScope = !hasRuleScope
            || rule!.IncludePaths.Any(pattern => MatchesPattern(normalized, pattern));

        return matchesGlobalScope && matchesRuleScope;
    }

    /// <summary>
    /// Devuelve true si el archivo debe ser ignorado por la regla indicada,
    /// considerando tanto las exclusiones globales como las específicas de la regla.
    /// </summary>
    public static bool IsPathExcluded(AnalyzerSettings settings, string ruleId, string filePath)
    {
        if (string.IsNullOrEmpty(filePath)) return false;

        var normalized = filePath.Replace('\\', '/');

        // Exclusiones globales
        if (settings.ExcludePaths?.Any(pattern => MatchesPattern(normalized, pattern)) == true)
            return true;

        // Exclusiones específicas de la regla
        var rule = GetRuleConfiguration(settings, ruleId);

        if (rule is not null && rule.ExcludePaths?.Any(pattern => MatchesPattern(normalized, pattern)) == true)
            return true;

        return false;
    }

    /// <summary>
    /// Devuelve true si la regla debe analizar el archivo indicado:
    /// la regla debe estar habilitada, el archivo debe caer dentro del scope
    /// efectivo y no debe coincidir con ninguna exclusión.
    /// </summary>
    public static bool ShouldAnalyzePath(AnalyzerSettings settings, string ruleId, string filePath) =>
        IsEnabled(settings, ruleId)
        && IsPathInScope(settings, ruleId, filePath)
        && !IsPathExcluded(settings, ruleId, filePath);

    /// <summary>
    /// Obtiene y deserializa las opciones avanzadas de una regla concreta.
    /// Si la sección no existe o es inválida, retorna una instancia por defecto.
    /// </summary>
    public static TOptions GetRuleOptions<TOptions>(AnalyzerSettings settings, string ruleId)
        where TOptions : new()
    {
        if (settings.RuleOptions is null || settings.RuleOptions.Count == 0)
            return new TOptions();

        var ruleOptions = settings.RuleOptions
            .FirstOrDefault(option => option.Key.Equals(ruleId, StringComparison.OrdinalIgnoreCase));

        if (string.IsNullOrWhiteSpace(ruleOptions.Key)
            || ruleOptions.Value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            return new TOptions();
        }

        try
        {
            return ruleOptions.Value.Deserialize<TOptions>(JsonOptions) ?? new TOptions();
        }
        catch
        {
            return new TOptions();
        }
    }

    /// <summary>
    /// Obtiene y deserializa opciones avanzadas compartidas entre varias reglas.
    /// Si la sección no existe o es inválida, retorna una instancia por defecto.
    /// </summary>
    public static TOptions GetSharedOptions<TOptions>(AnalyzerSettings settings, string key)
        where TOptions : new()
    {
        if (settings.SharedRuleOptions is null || settings.SharedRuleOptions.Count == 0)
            return new TOptions();

        var sharedOptions = settings.SharedRuleOptions
            .FirstOrDefault(option => option.Key.Equals(key, StringComparison.OrdinalIgnoreCase));

        if (string.IsNullOrWhiteSpace(sharedOptions.Key)
            || sharedOptions.Value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            return new TOptions();
        }

        try
        {
            return sharedOptions.Value.Deserialize<TOptions>(JsonOptions) ?? new TOptions();
        }
        catch
        {
            return new TOptions();
        }
    }

    /// <summary>
    /// Comprueba si la ruta coincide con el patrón de exclusión.
    /// Soporta dos modos:
    /// - fragmento simple de ruta (compatibilidad hacia atrás): comparación por contains, case-insensitive
    /// - glob: soporta * y ? dentro de un segmento, y ** para cruzar carpetas
    /// El patrón puede usar / o \ indistintamente.
    /// </summary>
    private static bool MatchesPattern(string normalizedPath, string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            return false;

        var normalizedPattern = pattern.Replace('\\', '/');
        if (!ContainsGlobWildcard(normalizedPattern))
            return normalizedPath.IndexOf(normalizedPattern, StringComparison.OrdinalIgnoreCase) >= 0;

        return BuildGlobRegex(normalizedPattern).IsMatch(normalizedPath);
    }

    private static bool ContainsGlobWildcard(string pattern)
        => pattern.IndexOf('*') >= 0 || pattern.IndexOf('?') >= 0;

    private static Regex BuildGlobRegex(string pattern)
    {
        var regexBuilder = new StringBuilder();
        var isRootedPattern = IsRootedPattern(pattern);

        regexBuilder.Append(isRootedPattern ? "^" : @"(?:^|.*/)");

        for (var index = 0; index < pattern.Length; index++)
        {
            var currentChar = pattern[index];

            if (currentChar == '*')
            {
                var isDoubleStar = index + 1 < pattern.Length && pattern[index + 1] == '*';
                if (isDoubleStar)
                {
                    regexBuilder.Append(".*");
                    index++;
                    continue;
                }

                regexBuilder.Append(@"[^/]*");
                continue;
            }

            if (currentChar == '?')
            {
                regexBuilder.Append(@"[^/]");
                continue;
            }

            if (currentChar == '/')
            {
                regexBuilder.Append("/");
                continue;
            }

            regexBuilder.Append(Regex.Escape(currentChar.ToString()));
        }

        regexBuilder.Append("$");

        return new Regex(
            regexBuilder.ToString(),
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    }

    private static bool IsRootedPattern(string pattern)
    {
        if (pattern.StartsWith("/", StringComparison.Ordinal))
            return true;

        return pattern.Length >= 2 && char.IsLetter(pattern[0]) && pattern[1] == ':';
    }

    private static RuleConfiguration? GetRuleConfiguration(AnalyzerSettings settings, string ruleId) =>
        settings.Rules.FirstOrDefault(r => r.RuleId.Equals(ruleId, StringComparison.OrdinalIgnoreCase));


    private static DiagnosticSeverity MapSeverity(RuleSeverity severity) => severity switch
    {
        RuleSeverity.Hidden => DiagnosticSeverity.Hidden,
        RuleSeverity.Suggestion => DiagnosticSeverity.Info,
        RuleSeverity.Warning => DiagnosticSeverity.Warning,
        RuleSeverity.Error => DiagnosticSeverity.Error,
        _ => DiagnosticSeverity.Warning
    };
}
