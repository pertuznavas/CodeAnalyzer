using CodeAnalyzer.CodeFixes.Base;
using CodeAnalyzer.CodeFixes.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;

namespace CodeAnalyzer.CodeFixes.Rules;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(NamespaceMustBeFileScopedCodeFixProvider)), Shared]
public sealed class NamespaceMustBeFileScopedCodeFixProvider : CodeFixProviderBase
{
    public override ImmutableArray<string> FixableDiagnosticIds => [RuleIds.R014];

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = await GetTargetDiagnosticAsync(context, RuleIds.R014, context.CancellationToken);
        if (diagnostic is null)
            return;

        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
            return;

        var node = root.FindNode(diagnostic.Location.SourceSpan);
        var namespaceDeclaration = node.FirstAncestorOrSelf<NamespaceDeclarationSyntax>();
        if (namespaceDeclaration is null)
            return;

        context.RegisterCodeFix(
            CodeAction.Create(
                CodeFixNames.ConvertToFileScopedNamespace,
                ct => ConvertAsync(context.Document, root, namespaceDeclaration, ct),
                equivalenceKey: CodeFixNames.ConvertToFileScopedNamespace),
            diagnostic);
    }

    private static Task<Document> ConvertAsync(
        Document document,
        SyntaxNode root,
        NamespaceDeclarationSyntax namespaceDeclaration,
        CancellationToken cancellationToken)
    {
        // Usar el token de cancelación para evitar la advertencia de parámetro no usado
        cancellationToken.ThrowIfCancellationRequested();

        var fileScoped = SyntaxFactory.FileScopedNamespaceDeclaration(
                attributeLists: namespaceDeclaration.AttributeLists,
                modifiers: namespaceDeclaration.Modifiers,
                namespaceKeyword: namespaceDeclaration.NamespaceKeyword,
                name: namespaceDeclaration.Name,
                semicolonToken: SyntaxFactory.Token(SyntaxKind.SemicolonToken),
                externs: namespaceDeclaration.Externs,
                usings: namespaceDeclaration.Usings,
                members: namespaceDeclaration.Members)
            .WithLeadingTrivia(namespaceDeclaration.GetLeadingTrivia())
            .WithTrailingTrivia(namespaceDeclaration.GetTrailingTrivia())
            .WithAdditionalAnnotations(Formatter.Annotation);

        var newRoot = root.ReplaceNode(namespaceDeclaration, fileScoped);
        return Task.FromResult(document.WithSyntaxRoot(newRoot));
    }
}