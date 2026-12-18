using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using System;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R015 – Todos los archivos deben terminar con un salto de línea final,
/// y la última línea debe estar en blanco real (sin espacios ni tabs).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FileMustEndWithBlankLineRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R015;
    public override string Title => "El archivo debe terminar con una línea en blanco";
    public override string MessageFormat => "{0}";
    public override string Description => "Todos los archivos deben terminar con un salto de línea final y la última línea debe estar en blanco real, sin espacios ni tabs.";
    public override string Category => "Formato";

    private const string MissingFinalNewLineMessage = "El archivo debe terminar con un salto de línea final.";
    private const string MissingBlankLineMessage = "El archivo debe terminar con una línea en blanco final.";
    private const string WhitespaceOnLastLineMessage = "La última línea del archivo debe estar en blanco real; no debe contener espacios ni tabs.";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxTreeAction(
            context,
            settings,
            ctx => AnalyzeSyntaxTree(ctx, descriptor));
    }

    private static void AnalyzeSyntaxTree(
        SyntaxTreeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var text = ctx.Tree.GetText(ctx.CancellationToken);
        var content = text.ToString();

        if (string.IsNullOrEmpty(content))
            return;

        var lastLine = text.Lines[text.Lines.Count - 1];
        var lastLineText = text.ToString(lastLine.Span);

        // Texto después del último salto de línea: solo espacios/tabs o código sin salto final.
        if (lastLineText.Length > 0)
        {
            ctx.ReportDiagnostic(CreateDiagnostic(
                descriptor,
                Location.Create(ctx.Tree, lastLine.Span),
                ContainsOnlyWhitespace(lastLineText)
                    ? WhitespaceOnLastLineMessage
                    : MissingFinalNewLineMessage));
            return;
        }

        // El archivo termina en salto de línea; la línea anterior también debe estar en blanco real.
        if (text.Lines.Count < 2)
            return;

        var previousLine = text.Lines[text.Lines.Count - 2];
        var previousLineText = text.ToString(previousLine.Span);

        if (previousLineText.Length == 0)
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            Location.Create(ctx.Tree, previousLine.Span),
            ContainsOnlyWhitespace(previousLineText)
                ? WhitespaceOnLastLineMessage
                : MissingBlankLineMessage));
    }

    private static bool ContainsOnlyWhitespace(string value)
    {
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] != ' ' && value[i] != '\t')
                return false;
        }

        return value.Length > 0;
    }
}