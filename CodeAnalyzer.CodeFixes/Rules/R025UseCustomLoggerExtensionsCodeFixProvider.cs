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

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UseCustomLoggerExtensionsCodeFixProvider)), Shared]
public sealed class UseCustomLoggerExtensionsCodeFixProvider : CodeFixProviderBase
{
    public override ImmutableArray<string> FixableDiagnosticIds => [RuleIds.R025];

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var diagnostic = await GetTargetDiagnosticAsync(context, RuleIds.R025, context.CancellationToken);
        if (diagnostic is null)
            return;

        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
            return;

        var node = root.FindNode(diagnostic.Location.SourceSpan);
        var memberAccess = node.FirstAncestorOrSelf<MemberAccessExpressionSyntax>();
        if (memberAccess is null)
            return;

        var newMethodName = GetReplacement(memberAccess.Name.Identifier.ValueText);
        if (newMethodName is null)
            return;

        context.RegisterCodeFix(
            CodeAction.Create(
                CodeFixNames.UseCustomLoggerExtensions,
                ct => FixAsync(context.Document, root, memberAccess, newMethodName, ct),
                equivalenceKey: CodeFixNames.UseCustomLoggerExtensions),
            diagnostic);
    }

    private static Task<Document> FixAsync(
        Document document,
        SyntaxNode root,
        MemberAccessExpressionSyntax memberAccess,
        string newMethodName,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var newName = SyntaxFactory.IdentifierName(newMethodName)
            .WithTriviaFrom(memberAccess.Name);

        var newMemberAccess = memberAccess.WithName(newName);
        var newRoot = root.ReplaceNode(memberAccess, newMemberAccess);

        return Task.FromResult(document.WithSyntaxRoot(newRoot));
    }

    private static string? GetReplacement(string methodName) => methodName switch
    {
        "LogInformation" => "Info",
        "LogWarning" => "Warn",
        "LogError" => "Error",
        "LogCritical" => "Crit",
        _ => null
    };
}