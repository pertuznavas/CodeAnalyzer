using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R026 – Promueve a error los using directives innecesarios y permite
/// exclusiones por archivo o fragmento de ruta desde analyzer-config.json.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnnecessaryUsingDirectiveRule : BaseAnalyzerRule
{
    private const string CompilerUnusedUsingId = "CS8019";
    private const string IdeUnusedUsingId = "IDE0005";

    public override string RuleId => RuleIds.R026;
    public override string Title => "Using innecesario";
    public override string MessageFormat => "El using '{0}' es innecesario y debe eliminarse.";
    public override string Description =>
        "Detecta directivas using innecesarias para que fallen como error de compilación " +
        "y permite excluir archivos o rutas específicas mediante analyzer-config.json.";
    public override string Category => "Convención";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        // Esta regla opera a nivel de compilación completa; ver RegisterGlobal.
    }

    public override void RegisterGlobal(AnalysisContext context, AnalyzerSettings settings)
    {
        RegisterCompilationAction(context, (ctx, loadedSettings, descriptor) =>
            AnalyzeCompilation(ctx, descriptor, loadedSettings));
    }

    private static void AnalyzeCompilation(
        CompilationAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        AnalyzerSettings settings)
    {
        var diagnosticsByTree = ctx.Compilation.GetDiagnostics(ctx.CancellationToken)
            .Where(IsUnusedUsingDiagnostic)
            .Where(diagnostic => diagnostic.Location.SourceTree is not null)
            .GroupBy(diagnostic => diagnostic.Location.SourceTree!)
            .ToDictionary(group => group.Key, group => group.ToArray());

        foreach (var tree in FilterByConfiguredPath(ctx.Compilation.SyntaxTrees, settings, RuleIds.R026, tree => tree.FilePath))
        {
            if (!diagnosticsByTree.TryGetValue(tree, out var diagnostics) || diagnostics.Length == 0)
                continue;

            var root = tree.GetRoot(ctx.CancellationToken);
            var reportedSpans = new HashSet<TextSpanWrapper>();

            foreach (var diagnostic in diagnostics)
            {
                var usingDirective = FindUsingDirective(root, diagnostic);
                if (usingDirective is null)
                    continue;

                var span = new TextSpanWrapper(usingDirective.SpanStart, usingDirective.Span.Length);
                if (!reportedSpans.Add(span))
                    continue;

                ctx.ReportDiagnostic(CreateDiagnostic(
                    descriptor,
                    usingDirective.GetLocation(),
                    GetUsingDisplayName(usingDirective)));
            }
        }
    }

    private static bool IsUnusedUsingDiagnostic(Diagnostic diagnostic) =>
        diagnostic.Id == CompilerUnusedUsingId || diagnostic.Id == IdeUnusedUsingId;

    private static UsingDirectiveSyntax? FindUsingDirective(SyntaxNode root, Diagnostic diagnostic)
    {
        var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
        var usingDirective = node.FirstAncestorOrSelf<UsingDirectiveSyntax>();
        if (usingDirective is not null)
            return usingDirective;

        return root.DescendantNodes()
            .OfType<UsingDirectiveSyntax>()
            .FirstOrDefault(candidate => candidate.Span.Contains(diagnostic.Location.SourceSpan));
    }

    private static string GetUsingDisplayName(UsingDirectiveSyntax usingDirective)
    {
        if (usingDirective.Alias is not null)
            return usingDirective.Alias.Name.Identifier.ValueText;

        if (usingDirective.Name is not null)
            return usingDirective.Name.ToString();

        return usingDirective.ToString();
    }

    private readonly struct TextSpanWrapper(int start, int length) : IEquatable<TextSpanWrapper>
    {
        public int Start { get; } = start;
        public int Length { get; } = length;

        public bool Equals(TextSpanWrapper other) =>
            Start == other.Start && Length == other.Length;

        public override bool Equals(object? obj) =>
            obj is TextSpanWrapper other && Equals(other);

        public override int GetHashCode() =>
            (Start * 397) ^ Length;
    }
}
