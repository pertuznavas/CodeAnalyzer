using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using System.Linq;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R010 – Prohíbe más de una línea en blanco consecutiva en cualquier parte del archivo.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NoMultipleBlankLinesRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R010;
    public override string Title => "Más de una línea en blanco consecutiva";
    public override string MessageFormat => "No se permiten más de una línea en blanco consecutiva. Elimine las líneas en blanco extra.";
    public override string Description => "Para mantener consistencia y legibilidad, no debe haber más de una línea en blanco seguida en ningún punto del archivo.";
    public override string Category => "Estilo";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);
        RegisterSyntaxTreeAction(
            context,
            settings,
            ctx => AnalyzeTree(ctx, descriptor));
    }

    private static void AnalyzeTree(SyntaxTreeAnalysisContext ctx, DiagnosticDescriptor descriptor)
    {
        var text = ctx.Tree.GetText(ctx.CancellationToken);

        int consecutiveBlank = 0;
        int firstBlankLine = -1;

        for (int i = 0; i < text.Lines.Count; i++)
        {
            var line = text.Lines[i];
            var content = text.ToString(line.Span);
            bool isBlank = IsBlankLine(content);

            if (isBlank)
            {
                consecutiveBlank++;
                if (consecutiveBlank == 1)
                    firstBlankLine = i;

                // Al llegar a 2 consecutivas, reportar UNA vez por el bloque
                if (consecutiveBlank == 2)
                {
                    var span = text.Lines[firstBlankLine].Span;
                    var location = Location.Create(ctx.Tree, TextSpan.FromBounds(span.Start, span.End));
                    ctx.ReportDiagnostic(Diagnostic.Create(descriptor, location));
                }
            }
            else
            {
                consecutiveBlank = 0;
                firstBlankLine = -1;
            }
        }
    }

    private static bool IsBlankLine(string lineContent)
    {
        if(lineContent.Any(ch => ch != ' ' && ch != '\t'))
            return false;
        return true;
    }
}