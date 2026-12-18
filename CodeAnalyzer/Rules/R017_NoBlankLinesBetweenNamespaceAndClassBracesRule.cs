using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Linq;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R017 – En namespaces con llaves, no debe haber líneas en blanco:
/// - entre la llave de apertura del namespace y la primera clase top-level
/// - entre la llave de cierre de la última clase top-level y la llave de cierre del namespace
/// Se permiten comentarios o documentación XML entre esos elementos,
/// pero sin líneas en blanco antes ni después de dichos comentarios.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NoBlankLinesBetweenNamespaceAndClassBracesRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R017;
    public override string Title => "No debe haber líneas en blanco entre llaves de namespace y clase";
    public override string MessageFormat => "{0}";
    public override string Description => "En namespaces con llaves no debe haber líneas en blanco entre la llave de apertura del namespace y la primera clase, ni entre la última clase y la llave de cierre del namespace. Se permiten comentarios y documentación XML, pero sin líneas en blanco adicionales.";
    public override string Category => "Formato";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeNamespace(ctx, descriptor),
            Microsoft.CodeAnalysis.CSharp.SyntaxKind.NamespaceDeclaration);
    }

    private static void AnalyzeNamespace(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var namespaceDeclaration = ctx.Node as NamespaceDeclarationSyntax;
        if (namespaceDeclaration is null)
            return;

        var topLevelClasses = namespaceDeclaration.Members
            .OfType<ClassDeclarationSyntax>()
            .ToList();

        if (topLevelClasses.Count == 0)
            return;

        var firstClass = topLevelClasses[0];
        var lastClass = topLevelClasses[topLevelClasses.Count - 1];

        AnalyzeOpeningSpacing(ctx, descriptor, namespaceDeclaration, firstClass);
        AnalyzeClosingSpacing(ctx, descriptor, namespaceDeclaration, lastClass);
    }

    private static void AnalyzeOpeningSpacing(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        NamespaceDeclarationSyntax namespaceDeclaration,
        ClassDeclarationSyntax firstClass)
    {
        var namespaceOpenBraceLine = GetStartLine(namespaceDeclaration.OpenBraceToken.GetLocation());
        var firstClassLine = GetStartLine(firstClass.GetFirstToken().GetLocation());

        var previousLine = namespaceOpenBraceLine;
        var trivia = firstClass.GetLeadingTrivia();

        foreach (var triviaItem in trivia)
        {
            if (!IsCommentOrDocumentationTrivia(triviaItem))
                continue;

            var triviaLine = GetStartLine(triviaItem.GetLocation());

            if (triviaLine != previousLine + 1)
            {
                ctx.ReportDiagnostic(CreateDiagnostic(
                    descriptor,
                    firstClass.Identifier.GetLocation(),
                    "No debe haber líneas en blanco entre la llave de apertura del namespace y la primera clase, incluso si hay comentarios o documentación."));
                return;
            }

            previousLine = GetEndLine(triviaItem);
        }

        if (firstClassLine != previousLine + 1)
        {
            ctx.ReportDiagnostic(CreateDiagnostic(
                descriptor,
                firstClass.Identifier.GetLocation(),
                "No debe haber líneas en blanco entre la llave de apertura del namespace y la primera clase, incluso si hay comentarios o documentación."));
        }
    }

    private static void AnalyzeClosingSpacing(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        NamespaceDeclarationSyntax namespaceDeclaration,
        ClassDeclarationSyntax lastClass)
    {
        var classCloseBrace = lastClass.CloseBraceToken;
        if (classCloseBrace.IsMissing)
            return;

        var classCloseBraceLine = GetStartLine(classCloseBrace.GetLocation());
        var namespaceCloseBraceLine = GetStartLine(namespaceDeclaration.CloseBraceToken.GetLocation());

        var nextLine = classCloseBraceLine;

        // Un comentario antes de la llave de cierre del namespace es trivia de esa llave, no de la clase.
        var trivia = lastClass.GetTrailingTrivia()
            .Concat(namespaceDeclaration.CloseBraceToken.LeadingTrivia);

        foreach (var triviaItem in trivia)
        {
            if (!IsCommentOrDocumentationTrivia(triviaItem))
                continue;

            var triviaLine = GetStartLine(triviaItem.GetLocation());

            if (triviaLine != nextLine + 1)
            {
                ctx.ReportDiagnostic(CreateDiagnostic(
                    descriptor,
                    namespaceDeclaration.CloseBraceToken.GetLocation(),
                    "No debe haber líneas en blanco entre la última clase y la llave de cierre del namespace, incluso si hay comentarios o documentación."));
                return;
            }

            nextLine = GetEndLine(triviaItem);
        }

        if (namespaceCloseBraceLine != nextLine + 1)
        {
            ctx.ReportDiagnostic(CreateDiagnostic(
                descriptor,
                namespaceDeclaration.CloseBraceToken.GetLocation(),
                "No debe haber líneas en blanco entre la última clase y la llave de cierre del namespace, incluso si hay comentarios o documentación."));
        }
    }

    private static bool IsCommentOrDocumentationTrivia(SyntaxTrivia trivia)
    {
        return trivia.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.SingleLineCommentTrivia)
            || trivia.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.MultiLineCommentTrivia)
            || trivia.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.SingleLineDocumentationCommentTrivia)
            || trivia.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.MultiLineDocumentationCommentTrivia);
    }

    private static int GetStartLine(Location location) => location.GetLineSpan().StartLinePosition.Line;

    /// <summary>
    /// Línea donde termina el contenido de la trivia. La documentación XML incluye el salto de
    /// línea final, así que su fin real es el carácter anterior.
    /// </summary>
    private static int GetEndLine(SyntaxTrivia trivia)
    {
        var span = trivia.Span;
        var lastCharacter = span.Length > 0 ? span.End - 1 : span.Start;

        return trivia.SyntaxTree!.GetText().Lines.GetLineFromPosition(lastCharacter).LineNumber;
    }
}