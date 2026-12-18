using CodeAnalyzer.Base;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;

namespace CodeAnalyzer.Registry;

/// <summary>
/// Descubre y registra automáticamente todas las reglas que implementan
/// <see cref="IAnalyzerRule"/> en el ensamblado actual.
/// Para agregar una nueva regla basta con crear la clase; no hay que tocar este archivo.
/// </summary>
public static class RuleRegistry
{
    private static readonly Lazy<IReadOnlyList<IAnalyzerRule>> _allRules =
        new(DiscoverRules, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>Todas las reglas disponibles en el analizador.</summary>
    public static IReadOnlyList<IAnalyzerRule> All => _allRules.Value;

    private static IReadOnlyList<IAnalyzerRule> DiscoverRules()
    {
        var ruleType = typeof(IAnalyzerRule);

        return Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false }
                        && ruleType.IsAssignableFrom(t))
            .Select(t => (IAnalyzerRule)Activator.CreateInstance(t)!)
            .OrderBy(r => r.RuleId)
            .ToList()
            .AsReadOnly();
    }
}