using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace CodeAnalyzer.Base;

public abstract class BaseAnalyzerRule : DiagnosticAnalyzer, IAnalyzerRule
{
    public abstract string RuleId { get; }
    public abstract string Title { get; }
    public abstract string MessageFormat { get; }
    public abstract string Description { get; }
    public abstract string Category { get; }

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        => [GetDescriptor(new AnalyzerSettings())];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(compilationCtx =>
        {
            var settings = AnalyzerConfigurationLoader.Load(compilationCtx.Options);
            if (!AnalyzerConfigurationLoader.IsEnabled(settings, RuleId))
                return;

            Register(compilationCtx, settings);
        });

        // RegisterGlobal necesita AnalysisContext (para RegisterCompilationAction).
        // Los settings se cargan dentro del callback de cada regla que lo implemente.
        RegisterGlobal(context, new AnalyzerSettings());
    }

    public DiagnosticDescriptor GetDescriptor(AnalyzerSettings settings)
    {
        var severity = AnalyzerConfigurationLoader.ResolveSeverity(settings, RuleId);
        return new DiagnosticDescriptor(
            id: RuleId,
            title: Title,
            messageFormat: MessageFormat,
            category: Category,
            defaultSeverity: severity,
            isEnabledByDefault: AnalyzerConfigurationLoader.IsEnabled(settings, RuleId),
            description: Description,
            helpLinkUri: $"https://github.com/pertuznavas/CodeAnalyzer/blob/main/CodeAnalyzer/Docs/Rules/{RuleId}.md");
    }

    public abstract void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings);

    public virtual void RegisterGlobal(AnalysisContext context, AnalyzerSettings settings) { }

    /// <summary>
    /// Registra una acción de compilación que carga la configuración efectiva,
    /// valida si la regla está habilitada y expone el descriptor ya resuelto.
    /// </summary>
    protected void RegisterCompilationAction(
        AnalysisContext context,
        Action<CompilationAnalysisContext, AnalyzerSettings, DiagnosticDescriptor> action)
    {
        context.RegisterCompilationAction(ctx =>
        {
            var settings = AnalyzerConfigurationLoader.Load(ctx.Options);
            if (!AnalyzerConfigurationLoader.IsEnabled(settings, RuleId))
                return;

            action(ctx, settings, GetDescriptor(settings));
        });
    }

    // ── Wrappers con exclusión automática de paths ─────────────────────────────

    /// <summary>
    /// Registra una acción de nodo que se omite automáticamente si el archivo
    /// no está dentro del ámbito aplicable según la configuración.
    /// </summary>
    protected void RegisterSyntaxNodeAction(
        CompilationStartAnalysisContext context,
        AnalyzerSettings settings,
        Action<SyntaxNodeAnalysisContext> action,
        params SyntaxKind[] syntaxKinds)
    {
        context.RegisterSyntaxNodeAction(ctx =>
        {
            if (!AnalyzerConfigurationLoader.ShouldAnalyzePath(settings, RuleId, ctx.Node.SyntaxTree.FilePath))
                return;
            action(ctx);
        }, syntaxKinds);
    }

    /// <summary>
    /// Registra una acción de árbol que se omite automáticamente si el archivo
    /// no está dentro del ámbito aplicable según la configuración.
    /// </summary>
    protected void RegisterSyntaxTreeAction(
        CompilationStartAnalysisContext context,
        AnalyzerSettings settings,
        Action<SyntaxTreeAnalysisContext> action)
    {
        context.RegisterSyntaxTreeAction(ctx =>
        {
            if (!AnalyzerConfigurationLoader.ShouldAnalyzePath(settings, RuleId, ctx.Tree.FilePath))
                return;
            action(ctx);
        });
    }

    protected static Diagnostic CreateDiagnostic(
        DiagnosticDescriptor descriptor,
        Location location,
        params object[] messageArgs)
        => Diagnostic.Create(descriptor, location, messageArgs);

    protected static IEnumerable<TItem> FilterByConfiguredPath<TItem>(
        IEnumerable<TItem> items,
        AnalyzerSettings settings,
        string ruleId,
        Func<TItem, string> pathSelector) =>
        items.Where(item => AnalyzerConfigurationLoader.ShouldAnalyzePath(settings, ruleId, pathSelector(item)));
}
