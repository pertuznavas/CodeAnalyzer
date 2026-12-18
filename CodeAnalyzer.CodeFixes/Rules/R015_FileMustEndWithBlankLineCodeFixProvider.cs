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

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(FileMustEndWithBlankLineCodeFixProvider)), Shared]
public sealed class FileMustEndWithBlankLineCodeFixProvider : CodeFixProviderBase
{
    public override ImmutableArray<string> FixableDiagnosticIds => [RuleIds.R015];

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = await GetTargetDiagnosticAsync(context, RuleIds.R015, context.CancellationToken);
        if (diagnostic is null)
            return;

        context.RegisterCodeFix(
            CodeAction.Create(
                CodeFixNames.AddFinalBlankLine,
                ct => FixAsync(context.Document, ct),
                equivalenceKey: CodeFixNames.AddFinalBlankLine),
            diagnostic);
    }

    private static async Task<Document> FixAsync(Document document, CancellationToken cancellationToken)
    {
        var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
        var content = text.ToString();

        var newline = content.Contains("\r\n") ? "\r\n" : "\n";
        var fixedContent = content.TrimEnd(' ', '\t', '\r', '\n') + newline + newline;

        return document.WithText(SourceText.From(fixedContent, text.Encoding));
    }
}