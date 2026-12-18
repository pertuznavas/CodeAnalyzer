using CodeAnalyzer.CodeFixes.Base;
using CodeAnalyzer.CodeFixes.Helpers;
using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Immutable;
using System.Composition;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CodeAnalyzer.CodeFixes.Rules;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(AttributePlacementCodeFixProvider)), Shared]
public sealed class AttributePlacementCodeFixProvider : CodeFixProviderBase
{
    public override ImmutableArray<string> FixableDiagnosticIds => [RuleIds.R013];

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = await GetTargetDiagnosticAsync(context, RuleIds.R013, context.CancellationToken);
        if (diagnostic is null)
            return;

        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
            return;

        // El diagnóstico se ubica en el nombre del miembro; la posición del atributo viaja en sus propiedades.
        var attributeList = diagnostic.Properties.TryGetValue(AttributePlacementRule.AttributeListSpanStartProperty, out var spanStart)
            && int.TryParse(spanStart, NumberStyles.Integer, CultureInfo.InvariantCulture, out var position)
                ? root.FindToken(position).Parent?.FirstAncestorOrSelf<AttributeListSyntax>()
                : root.FindNode(diagnostic.Location.SourceSpan).FirstAncestorOrSelf<AttributeListSyntax>();
        if (attributeList is null)
            return;

        context.RegisterCodeFix(
            CodeAction.Create(
                CodeFixNames.RepositionAttribute,
                ct => FixAttributePlacementAsync(context.Document, root, attributeList, ct),
                equivalenceKey: CodeFixNames.RepositionAttribute),
            diagnostic);
    }

    private static async Task<Document> FixAttributePlacementAsync(
        Document document,
        SyntaxNode root,
        AttributeListSyntax attributeList,
        CancellationToken cancellationToken)
    {
        // Usar el token de cancelación para evitar la advertencia de parámetro no usado
        cancellationToken.ThrowIfCancellationRequested();

        if (attributeList.Parent is ParameterSyntax)
        {
            // Une el atributo y el tipo del parámetro en la misma línea, conservando la indentación.
            var closeBracket = attributeList.CloseBracketToken;
            var nextToken = closeBracket.GetNextToken();

            var newRoot = root.ReplaceTokens(
                [closeBracket, nextToken],
                (original, _) => original == closeBracket
                    ? original.WithTrailingTrivia(SyntaxFactory.Space)
                    : original.WithLeadingTrivia());

            return document.WithSyntaxRoot(newRoot);
        }

        if (attributeList.Parent is MemberDeclarationSyntax member)
        {
            // Pasa la declaración a la línea siguiente con la misma indentación del miembro.
            var endOfLine = root.DescendantTrivia().FirstOrDefault(trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia));
            if (endOfLine == default)
                endOfLine = SyntaxFactory.CarriageReturnLineFeed;

            var indentation = member.GetLeadingTrivia().LastOrDefault(trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia));
            var trailingTrivia = indentation == default
                ? SyntaxFactory.TriviaList(endOfLine)
                : SyntaxFactory.TriviaList(endOfLine, indentation);

            var newRoot = root.ReplaceNode(attributeList, attributeList.WithTrailingTrivia(trailingTrivia));
            return document.WithSyntaxRoot(newRoot);
        }

        return document;
    }
}