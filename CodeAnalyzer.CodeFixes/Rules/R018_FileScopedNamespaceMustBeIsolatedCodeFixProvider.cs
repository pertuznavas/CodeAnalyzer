using CodeAnalyzer.CodeFixes.Base;
using CodeAnalyzer.CodeFixes.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CodeAnalyzer.CodeFixes.Rules;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(FileScopedNamespaceMustBeIsolatedCodeFixProvider)), Shared]
public sealed class FileScopedNamespaceMustBeIsolatedCodeFixProvider : CodeFixProviderBase
{
    public override ImmutableArray<string> FixableDiagnosticIds => [RuleIds.R018];

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = await GetTargetDiagnosticAsync(context, RuleIds.R018, context.CancellationToken);
        if (diagnostic is null)
            return;

        context.RegisterCodeFix(
            CodeAction.Create(
                CodeFixNames.FixFileScopedNamespaceSpacing,
                ct => FixAsync(context.Document, ct),
                equivalenceKey: CodeFixNames.FixFileScopedNamespaceSpacing),
            diagnostic);
    }

    private static async Task<Document> FixAsync(Document document, CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
            return document;

        var fileScoped = root.DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.FileScopedNamespaceDeclarationSyntax>().FirstOrDefault();
        if (fileScoped is null)
            return document;

        var lines = text.ToString().Replace("\r\n", "\n").Split('\n').ToList();
        var nsLine = fileScoped.NamespaceKeyword.GetLocation().GetLineSpan().StartLinePosition.Line;
        var semicolonLine = fileScoped.SemicolonToken.GetLocation().GetLineSpan().StartLinePosition.Line;

        while (nsLine > 0 && string.IsNullOrWhiteSpace(lines[nsLine - 1]) && !HasUsingAbove(lines, nsLine))
            lines.RemoveAt(nsLine - 1);

        var insertAfter = semicolonLine + 1;
        while (insertAfter < lines.Count && string.IsNullOrWhiteSpace(lines[insertAfter]))
            lines.RemoveAt(insertAfter);

        lines.Insert(insertAfter, string.Empty);

        var fixedText = string.Join("\n", lines);
        if (text.ToString().Contains("\r\n"))
            fixedText = fixedText.Replace("\n", "\r\n");

        return document.WithText(SourceText.From(fixedText, text.Encoding));
    }

    private static bool HasUsingAbove(System.Collections.Generic.List<string> lines, int nsLine)
    {
        for (var i = nsLine - 1; i >= 0; i--)
        {
            var line = lines[i].Trim();
            if (line.Length == 0)
                continue;

            return line.StartsWith("using ");
        }

        return false;
    }
}