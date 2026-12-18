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

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MethodShouldUseExpressionBodyCodeFixProvider)), Shared]
public sealed class MethodShouldUseExpressionBodyCodeFixProvider : CodeFixProviderBase
{
    public override ImmutableArray<string> FixableDiagnosticIds => [RuleIds.R019];

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = await GetTargetDiagnosticAsync(context, RuleIds.R019, context.CancellationToken);
        if (diagnostic is null)
            return;

        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
            return;

        var node = root.FindNode(diagnostic.Location.SourceSpan);

        var method = node.FirstAncestorOrSelf<MethodDeclarationSyntax>();
        if (method is not null)
        {
            context.RegisterCodeFix(
                CodeAction.Create(
                    CodeFixNames.UseExpressionBody,
                    ct => ConvertMethodAsync(context.Document, root, method, ct),
                    equivalenceKey: CodeFixNames.UseExpressionBody),
                diagnostic);
            return;
        }

        var localFunction = node.FirstAncestorOrSelf<LocalFunctionStatementSyntax>();
        if (localFunction is not null)
        {
            context.RegisterCodeFix(
                CodeAction.Create(
                    CodeFixNames.UseExpressionBody,
                    ct => ConvertLocalFunctionAsync(context.Document, root, localFunction, ct),
                    equivalenceKey: CodeFixNames.UseExpressionBody),
                diagnostic);
        }
    }

    private static Task<Document> ConvertMethodAsync(
        Document document,
        SyntaxNode root,
        MethodDeclarationSyntax method,
        CancellationToken cancellationToken)
    {
        // Usar el token de cancelación para evitar la advertencia de parámetro no usado
        cancellationToken.ThrowIfCancellationRequested();

        if (method.Body is null || method.Body.Statements.Count != 1)
            return Task.FromResult(document);

        var statement = method.Body.Statements[0];
        ArrowExpressionClauseSyntax? arrow = CreateArrow(statement);
        if (arrow is null)
            return Task.FromResult(document);

        var semicolon = SyntaxFactory.Token(SyntaxKind.SemicolonToken);
        var newMethod = method
            .WithBody(null)
            .WithExpressionBody(arrow)
            .WithSemicolonToken(semicolon)
            .WithAdditionalAnnotations(Formatter.Annotation);

        return Task.FromResult(document.WithSyntaxRoot(root.ReplaceNode(method, newMethod)));
    }

    private static Task<Document> ConvertLocalFunctionAsync(
        Document document,
        SyntaxNode root,
        LocalFunctionStatementSyntax localFunction,
        CancellationToken cancellationToken)
    {
        // Usar el token de cancelación para evitar la advertencia de parámetro no usado
        cancellationToken.ThrowIfCancellationRequested();

        if (localFunction.Body is null || localFunction.Body.Statements.Count != 1)
            return Task.FromResult(document);

        var statement = localFunction.Body.Statements[0];
        ArrowExpressionClauseSyntax? arrow = CreateArrow(statement);
        if (arrow is null)
            return Task.FromResult(document);

        var semicolon = SyntaxFactory.Token(SyntaxKind.SemicolonToken);
        var newLocalFunction = localFunction
            .WithBody(null)
            .WithExpressionBody(arrow)
            .WithSemicolonToken(semicolon)
            .WithAdditionalAnnotations(Formatter.Annotation);

        return Task.FromResult(document.WithSyntaxRoot(root.ReplaceNode(localFunction, newLocalFunction)));
    }

    private static ArrowExpressionClauseSyntax? CreateArrow(StatementSyntax statement)
    {
        return statement switch
        {
            ReturnStatementSyntax r when r.Expression is not null
                => SyntaxFactory.ArrowExpressionClause(r.Expression),
            ExpressionStatementSyntax e
                => SyntaxFactory.ArrowExpressionClause(e.Expression),
            ThrowStatementSyntax t when t.Expression is not null
                => SyntaxFactory.ArrowExpressionClause(SyntaxFactory.ThrowExpression(t.ThrowKeyword, t.Expression)),
            _ => null
        };
    }
}