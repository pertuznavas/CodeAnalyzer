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

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MethodSignatureMustStartOnSingleLineCodeFixProvider)), Shared]
public sealed class MethodSignatureMustStartOnSingleLineCodeFixProvider : CodeFixProviderBase
{
    public override ImmutableArray<string> FixableDiagnosticIds => [RuleIds.R021];

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = await GetTargetDiagnosticAsync(context, RuleIds.R021, context.CancellationToken);
        if (diagnostic is null)
            return;

        context.RegisterCodeFix(
            CodeAction.Create(
                CodeFixNames.NormalizeMethodSignatureLine,
                ct => FixAsync(context.Document, diagnostic, ct),
                equivalenceKey: CodeFixNames.NormalizeMethodSignatureLine),
            diagnostic);
    }

    private static async Task<Document> FixAsync(
        Document document,
        Diagnostic diagnostic,
        CancellationToken cancellationToken)
    {
        var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
        //'var span = diagnostic.Location.SourceSpan;'
        var lineSpan = diagnostic.Location.GetLineSpan();
        var identifierLine = lineSpan.StartLinePosition.Line;

        if (identifierLine <= 0 || identifierLine >= text.Lines.Count)
            return document;

        var line = text.Lines[identifierLine];
        var previousLine = text.Lines[identifierLine - 1];

        var merged = text.ToString(previousLine.Span).TrimEnd() + " " + text.ToString(line.Span).TrimStart();
        var replaceSpan = TextSpan.FromBounds(previousLine.Start, line.End);

        var newText = text.WithChanges(new TextChange(replaceSpan, merged));
        return document.WithText(newText);
    }
}