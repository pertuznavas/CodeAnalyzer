using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R022 – Debe existir al menos una línea en blanco antes de un return,
/// salvo que el return sea la primera instrucción del bloque.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BlankLineBeforeReturnRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R022;
    public override string Title => "Debe existir una línea en blanco antes de un return";
    public override string MessageFormat => "Debe existir una línea en blanco antes del return.";
    public override string Description => "Todo return que no sea la primera instrucción de su bloque debe tener al menos una línea en blanco antes para mejorar la legibilidad.";
    public override string Category => "Formato";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeReturn(ctx, descriptor),
            SyntaxKind.ReturnStatement);
    }

    private static void AnalyzeReturn(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var returnStatement = (ReturnStatementSyntax)ctx.Node;
        if (returnStatement.Parent is not BlockSyntax block)
            return;

        var statements = block.Statements;
        var returnIndex = statements.IndexOf(returnStatement);

        if (returnIndex <= 0)
            return;

        var previousStatement = statements[returnIndex - 1];

        var previousEndLine = previousStatement.GetLocation().GetLineSpan().EndLinePosition.Line;
        var returnStartLine = returnStatement.GetLocation().GetLineSpan().StartLinePosition.Line;

        // Debe haber al menos una línea realmente en blanco entre ambas instrucciones;
        // una línea con solo un comentario no cuenta.
        // Ejemplo válido:
        // línea 10 -> statement anterior
        // línea 11 -> línea en blanco
        // línea 12 -> // comentario opcional
        // línea 13 -> return
        var text = returnStatement.SyntaxTree.GetText(ctx.CancellationToken);
        for (var line = previousEndLine + 1; line < returnStartLine; line++)
        {
            if (string.IsNullOrWhiteSpace(text.Lines[line].ToString()))
                return;
        }

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            returnStatement.ReturnKeyword.GetLocation()));
    }
}