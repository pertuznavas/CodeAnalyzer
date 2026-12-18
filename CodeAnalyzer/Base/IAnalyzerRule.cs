using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using CodeAnalyzer.Configuration;

namespace CodeAnalyzer.Base;

/// <summary>
/// Contrato que debe cumplir toda regla del analizador.
/// </summary>
public interface IAnalyzerRule
{
    /// <summary>Identificador unico de la regla (ej. "R001").</summary>
    string RuleId { get; }

    /// <summary>
    /// Registra acciones de nodo/sintaxis dentro de un CompilationStartAction.
    /// Es el punto de registro para la mayoria de las reglas.
    /// </summary>
    void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings);

    /// <summary>
    /// Registra acciones que requieren el AnalysisContext completo,
    /// como RegisterCompilationAction. Solo debe sobrescribirse cuando
    /// Register no es suficiente (p. ej. analisis global de estructura).
    /// Por defecto no hace nada.
    /// </summary>
    void RegisterGlobal(AnalysisContext context, AnalyzerSettings settings);

    /// <summary>
    /// Expone el descriptor base de la regla (usado para SupportedDiagnostics).
    /// </summary>
    DiagnosticDescriptor GetDescriptor(AnalyzerSettings settings);
}