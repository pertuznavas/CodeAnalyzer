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

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(BlankLineBeforeAttributeCodeFixProvider)), Shared]
public sealed class BlankLineBeforeAttributeCodeFixProvider : CodeFixProviderBase
{
    public override ImmutableArray<string> FixableDiagnosticIds => [RuleIds.R009];

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = await GetTargetDiagnosticAsync(context, RuleIds.R009, context.CancellationToken);
        if (diagnostic is null)
            return;

        context.RegisterCodeFix(
            CodeAction.Create(
                CodeFixNames.AddBlankLineBeforeAttribute,
                ct => AddBlankLineBeforeAsync(context.Document, diagnostic, ct),
                equivalenceKey: CodeFixNames.AddBlankLineBeforeAttribute),
            diagnostic);
    }

    private static async Task<Document> AddBlankLineBeforeAsync(
        Document document,
        Diagnostic diagnostic,
        CancellationToken cancellationToken)
    {
        var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
        var lineSpan = diagnostic.Location.GetLineSpan();
        var startLine = lineSpan.StartLinePosition.Line;

        if (startLine < 0 || startLine >= text.Lines.Count)
            return document;

        var insertPosition = text.Lines[startLine].Start;
        var newline = text.Lines[0].EndIncludingLineBreak - text.Lines[0].End > 0
            ? text.ToString(TextSpan.FromBounds(text.Lines[0].End, text.Lines[0].EndIncludingLineBreak))
            : "\n";

        var newText = text.WithChanges(new TextChange(new TextSpan(insertPosition, 0), newline));
        return document.WithText(newText);
    }
}