namespace CodeAnalyzer.CodeFixes.Helpers;

internal static class CodeFixNames
{
    public const string AddAsyncSuffix = $"{RuleIds.R002} Agregar sufijo Async";
    public const string AddBlankLineAfterBlock = $"{RuleIds.R008} Agregar línea en blanco después del bloque";
    public const string AddBlankLineBeforeAttribute = $"{RuleIds.R009} Agregar línea en blanco antes del atributo";
    public const string RepositionAttribute = $"{RuleIds.R013} Reubicar atributo";
    public const string ConvertToFileScopedNamespace = $"{RuleIds.R014} Convertir a file-scoped namespace";
    public const string AddFinalBlankLine = $"{RuleIds.R015} Agregar línea en blanco al final del archivo";
    public const string FixFileScopedNamespaceSpacing = $"{RuleIds.R018} Corregir espaciado del file-scoped namespace";
    public const string UseExpressionBody = $"{RuleIds.R019} Usar cuerpo de expresión";
    public const string NormalizeMethodSignatureLine = $"{RuleIds.R021} Poner inicio de firma en una sola línea";
    public const string UseSemicolonForEmptyType = $"{RuleIds.R023} Reemplazar cuerpo vacío por punto y coma";
    public const string UseCustomLoggerExtensions = $"{RuleIds.R025} Usar extensiones personalizadas del logger";
}
