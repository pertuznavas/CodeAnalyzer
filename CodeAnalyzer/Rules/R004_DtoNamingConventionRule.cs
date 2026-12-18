using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R004 – Valida que las clases dentro de la estructura
/// <c>Modules/{Modulo}/DTOs/</c> usen el sufijo correcto según su carpeta:
/// <list type="bullet">
///   <item><c>…/DTOs/**/Requests/</c>  → sufijo <b>Request</b></item>
///   <item><c>…/DTOs/**/Responses/</c> → sufijo <b>Response</b></item>
///   <item><c>…/DTOs/</c> (raíz, sin Requests ni Responses) → sufijo <b>Dto</b></item>
/// </list>
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DtoNamingConventionRule : BaseAnalyzerRule
{
    // ── Metadatos ──────────────────────────────────────────────────────────────

    public override string RuleId => RuleIds.R004;
    public override string Title => "Convención de nombres para DTOs";
    public override string MessageFormat => "La clase '{0}' está en una carpeta '{1}' y debe terminar con el sufijo '{2}'.";
    public override string Description =>
        "Las clases dentro de Modules/{Modulo}/DTOs/ deben usar el sufijo que corresponde " +
        "a su ubicación: 'Request' si está en una carpeta Requests, 'Response' si está en " +
        "Responses, o 'Dto' si está en la raíz de DTOs (clase compartida Request+Response).";
    public override string Category => "Nomenclatura";

    // ── Registro ───────────────────────────────────────────────────────────────

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeClassDeclaration(ctx, descriptor),
            SyntaxKind.ClassDeclaration);
    }

    // ── Análisis ───────────────────────────────────────────────────────────────

    private static void AnalyzeClassDeclaration(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var classDecl = (ClassDeclarationSyntax)ctx.Node;

        if (classDecl.Parent is ClassDeclarationSyntax) // Solo clases de primer nivel o anidadas directamente en el archivo; ignorar clases anidadas dentro de otras clases
            return;

        var filePath = ctx.Node.SyntaxTree.FilePath;
        if (string.IsNullOrEmpty(filePath))
            return;

        var dtoContext = ResolveDtoContext(filePath);
        if (dtoContext is null)
            return; // El archivo no pertenece a la estructura de DTOs

        var className = classDecl.Identifier.ValueText;
        var expectedSuffix = dtoContext.ExpectedSuffix;

        if (!className.EndsWith(expectedSuffix, StringComparison.Ordinal))
        {
            ctx.ReportDiagnostic(Diagnostic.Create(
                descriptor,
                classDecl.Identifier.GetLocation(),
                className,
                dtoContext.FolderKind,
                expectedSuffix));
        }
    }

    // ── Resolución del contexto DTO ────────────────────────────────────────────

    private static DtoContext? ResolveDtoContext(string filePath)
    {
        // Normalizar separadores para comparar de forma uniforme en Windows/Linux
        var normalized = filePath.Replace('\\', '/');

        // Buscar el segmento "Modules/.../DTOs" (case-sensitive, convención del proyecto)
        var dtosIndex = IndexOfDtosSegment(normalized);
        if (dtosIndex < 0)
            return null;

        // Extraer la parte de la ruta a partir de "DTOs/"
        var afterDtos = normalized.Substring(dtosIndex + "DTOs/".Length);

        // ¿Hay algún segmento "Requests" en la ruta restante?
        if (ContainsSegment(afterDtos, "Requests"))
            return new DtoContext("Requests", "Request");

        // ¿Hay algún segmento "Responses" en la ruta restante?
        if (ContainsSegment(afterDtos, "Responses"))
            return new DtoContext("Responses", "Response");

        // Está dentro de DTOs pero no en Requests ni Responses → DTO compartido
        return new DtoContext("DTOs", "Dto");
    }

    /// <summary>
    /// Devuelve el índice del inicio del segmento "DTOs/" dentro de una ruta
    /// que también contenga "Modules/" como ancestro.
    /// </summary>
    private static int IndexOfDtosSegment(string normalizedPath)
    {
        // Verificar que la ruta pase por "Modules/"
        var modulosIdx = normalizedPath.IndexOf("/Modules/", StringComparison.Ordinal);
        if (modulosIdx < 0)
        {
            // Soporte para rutas que comienzan directamente con "Modules/"
            if (!normalizedPath.StartsWith("Modules/", StringComparison.Ordinal))
                return -1;
            modulosIdx = -1; // se buscará desde el inicio
        }

        var searchFrom = modulosIdx + 1; // avanzar tras la barra anterior
        var dtosIdx = normalizedPath.IndexOf("/DTOs/", searchFrom, StringComparison.Ordinal);
        return dtosIdx >= 0 ? dtosIdx + 1 : -1; // +1 para apuntar a "D" de "DTOs"
    }

    /// <summary>
    /// Comprueba que <paramref name="segment"/> aparezca como segmento completo
    /// (entre barras o al final) dentro de <paramref name="path"/>.
    /// </summary>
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

    // ── Tipo auxiliar ──────────────────────────────────────────────────────────

    private sealed class DtoContext
    {
        public string FolderKind { get; }
        public string ExpectedSuffix { get; }

        public DtoContext(string folderKind, string expectedSuffix)
        {
            FolderKind = folderKind;
            ExpectedSuffix = expectedSuffix;
        }
    }
}