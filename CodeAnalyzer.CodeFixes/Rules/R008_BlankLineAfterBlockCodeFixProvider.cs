using CodeAnalyzer.CodeFixes.Base;
using CodeAnalyzer.CodeFixes.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;

namespace CodeAnalyzer.CodeFixes.Rules;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(BlankLineAfterBlockCodeFixProvider)), Shared]
public sealed class BlankLineAfterBlockCodeFixProvider : CodeFixProviderBase
{
    public override ImmutableArray<string> FixableDiagnosticIds => [RuleIds.R008];

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = await GetTargetDiagnosticAsync(context, RuleIds.R008, context.CancellationToken);
        if (diagnostic is null)
            return;

        context.RegisterCodeFix(
            CodeAction.Create(
                CodeFixNames.AddBlankLineAfterBlock,
                ct => AddBlankLineAfterAsync(context.Document, diagnostic, ct),
                equivalenceKey: CodeFixNames.AddBlankLineAfterBlock),
            diagnostic);
    }

    private static async Task<Document> AddBlankLineAfterAsync(
        Document document,
        Diagnostic diagnostic,
        CancellationToken cancellationToken)
    {
        var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
        var lineSpan = diagnostic.Location.GetLineSpan();

        var endLine = lineSpan.EndLinePosition.Line;
        if (endLine < 0 || endLine >= text.Lines.Count)
            return document;

        var insertPosition = text.Lines[endLine].End;
        var newline = text.Lines.Count > 0 &&
              text.Lines[0].EndIncludingLineBreak - text.Lines[0].End > 0
            ? text.ToString(TextSpan.FromBounds(text.Lines[0].End, text.Lines[0].EndIncludingLineBreak))
            : "\n";

        var newText = text.WithChanges(new TextChange(new TextSpan(insertPosition, 0), newline));
        return document.WithText(newText);
    }
}