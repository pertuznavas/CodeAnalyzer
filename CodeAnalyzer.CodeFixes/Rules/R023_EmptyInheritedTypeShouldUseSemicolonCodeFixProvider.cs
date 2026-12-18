using CodeAnalyzer.CodeFixes.Base;
using CodeAnalyzer.CodeFixes.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;

namespace CodeAnalyzer.CodeFixes.Rules;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(EmptyInheritedTypeShouldUseSemicolonCodeFixProvider)), Shared]
public sealed class EmptyInheritedTypeShouldUseSemicolonCodeFixProvider : CodeFixProviderBase
{
    public override ImmutableArray<string> FixableDiagnosticIds  => [RuleIds.R023];

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = await GetTargetDiagnosticAsync(context, RuleIds.R023, context.CancellationToken);
        if (diagnostic is null)
            return;

        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
            return;

        var node = root.FindNode(diagnostic.Location.SourceSpan);
        var typeDeclaration = node.FirstAncestorOrSelf<TypeDeclarationSyntax>();
        if (typeDeclaration is null)
            return;

        context.RegisterCodeFix(
            CodeAction.Create(
                CodeFixNames.UseSemicolonForEmptyType,
                ct => FixAsync(context.Document, root, typeDeclaration, ct),
                equivalenceKey: CodeFixNames.UseSemicolonForEmptyType),
            diagnostic);
    }

    private static Task<Document> FixAsync(
        Document document,
        SyntaxNode root,
        TypeDeclarationSyntax declaration,
        CancellationToken cancellationToken)
    {
        // Usar el token de cancelación para evitar la advertencia de parámetro no usado
        cancellationToken.ThrowIfCancellationRequested();

        if (declaration.OpenBraceToken.IsMissing || declaration.CloseBraceToken.IsMissing)
            return Task.FromResult(document);

        var semicolon = SyntaxFactory.Token(SyntaxKind.SemicolonToken)
            .WithTrailingTrivia(declaration.GetTrailingTrivia());

        var newDeclaration = declaration
            .WithOpenBraceToken(default)
            .WithMembers([])
            .WithCloseBraceToken(default)
            .WithSemicolonToken(semicolon);

        var newRoot = root.ReplaceNode(declaration, newDeclaration);
        return Task.FromResult(document.WithSyntaxRoot(newRoot));
    }
}