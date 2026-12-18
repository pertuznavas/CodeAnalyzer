using CodeAnalyzer.CodeFixes.Base;
using CodeAnalyzer.CodeFixes.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Rename;
using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;

namespace CodeAnalyzer.CodeFixes.Rules;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(AsyncMethodNamingCodeFixProvider)), Shared]
public sealed class AsyncMethodNamingCodeFixProvider : CodeFixProviderBase
{
    public override ImmutableArray<string> FixableDiagnosticIds => [RuleIds.R002];

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = await GetTargetDiagnosticAsync(context, RuleIds.R002, context.CancellationToken);
        if (diagnostic is null)
            return;

        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
            return;

        var node = root.FindNode(diagnostic.Location.SourceSpan);
        var method = node.FirstAncestorOrSelf<MethodDeclarationSyntax>();
        if (method is null)
            return;

        var oldName = method.Identifier.ValueText;
        if (oldName.EndsWith("Async"))
            return;

        var newName = oldName + "Async";

        context.RegisterCodeFix(
            CodeAction.Create(
                CodeFixNames.AddAsyncSuffix,
                ct => RenameMethodAsync(context.Document, method, newName, ct),
                equivalenceKey: CodeFixNames.AddAsyncSuffix),
            diagnostic);
    }

    private static async Task<Solution> RenameMethodAsync(
        Document document,
        MethodDeclarationSyntax method,
        string newName,
        CancellationToken cancellationToken)
    {
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        if (semanticModel is null)
            return document.Project.Solution;

        var symbol = semanticModel.GetDeclaredSymbol(method, cancellationToken);
        if (symbol is null)
            return document.Project.Solution;

        // Use the newer overload that takes SymbolRenameOptions to avoid the obsolete API.
        // Passing 'default' for options to preserve behavior when explicit options aren't required.
        return await Renamer.RenameSymbolAsync(
            document.Project.Solution,
            symbol,
            default,
            newName,
            cancellationToken).ConfigureAwait(false);
    }
}