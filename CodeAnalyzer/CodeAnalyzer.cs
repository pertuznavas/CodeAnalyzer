using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using CodeAnalyzer.Configuration;
using CodeAnalyzer.Registry;
using System.Linq;

namespace CodeAnalyzer;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CodeAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [.. RuleRegistry.All.Select(r => r.GetDescriptor(new AnalyzerSettings()))];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        // Registro de nodo a nodo: carga config una sola vez por compilacion
        context.RegisterCompilationStartAction(compilationCtx =>
        {
            var settings = AnalyzerConfigurationLoader.Load(compilationCtx.Options);
            foreach (var rule in RuleRegistry.All.Where(rule => AnalyzerConfigurationLoader.IsEnabled(settings, rule.RuleId)))
            {
                rule.Register(compilationCtx, settings);
            }
        });

        // RegisterGlobal requiere AnalysisContext (para RegisterCompilationAction).
        // Cada regla que lo implemente carga sus propios settings dentro del callback.
        foreach (var rule in RuleRegistry.All)
            rule.RegisterGlobal(context, new AnalyzerSettings());
    }
}