using System.Reflection;

namespace CodeAnalyzer.Tests.Verifiers;

/// <summary>
/// Las pruebas que ejecutan el <see cref="CodeAnalyzer"/> completo corren todas las reglas.
/// Este helper devuelve los IDs de las demás reglas para desactivarlos con
/// <c>DisabledDiagnostics</c>, así una regla nueva no rompe las pruebas de otra.
/// </summary>
internal static class RuleIsolation
{
    private static readonly string[] AllRuleIds = [.. typeof(RuleIds)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(field => field.IsLiteral && field.FieldType == typeof(string))
        .Select(field => (string)field.GetRawConstantValue()!)];

    public static IEnumerable<string> OtherRuleIds(string ruleIdUnderTest)
        => AllRuleIds.Where(ruleId => ruleId != ruleIdUnderTest);
}
