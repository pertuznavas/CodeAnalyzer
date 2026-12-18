using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using System;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R018 – El file-scoped namespace debe estar aislado:
/// - si hay usings antes del namespace, debe haber exactamente una línea en blanco
///   o un bloque contiguo de comentarios/documentación XML sin líneas en blanco adicionales
/// - si no hay usings, el namespace debe estar en la primera línea del archivo
/// - entre el namespace y la primera clase top-level debe haber exactamente una línea en blanco
///   o un bloque contiguo de comentarios/documentación XML sin líneas en blanco adicionales
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FileScopedNamespaceMustBeIsolatedRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R018;
    public override string Title => "El namespace debe estar aislado";
    public override string MessageFormat => "{0}";
    public override string Description => "El file-scoped namespace debe quedar aislado correctamente respecto a los usings y a la primera clase. Se permite una línea en blanco o un bloque contiguo de comentarios/documentación XML sin líneas en blanco adicionales.";
    public override string Category => "Formato";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeFileScopedNamespace(ctx, descriptor),
            SyntaxKind.FileScopedNamespaceDeclaration);
    }

    private static void AnalyzeFileScopedNamespace(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var namespaceDeclaration = (FileScopedNamespaceDeclarationSyntax)ctx.Node;
        var syntaxTree = namespaceDeclaration.SyntaxTree;
        var text = syntaxTree.GetText(ctx.CancellationToken);
        var root = syntaxTree.GetCompilationUnitRoot(ctx.CancellationToken);

        AnalyzeSpacingBeforeNamespace(ctx, descriptor, namespaceDeclaration, root, text);
        AnalyzeSpacingAfterNamespace(ctx, descriptor, namespaceDeclaration, text);
    }

    private static void AnalyzeSpacingBeforeNamespace(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        FileScopedNamespaceDeclarationSyntax namespaceDeclaration,
        CompilationUnitSyntax root,
        SourceText text)
    {
        var namespaceLine = GetStartLine(namespaceDeclaration.NamespaceKeyword.GetLocation());

        if (root.Usings.Count == 0)
        {
            if (namespaceLine != 0)
            {
                ctx.ReportDiagnostic(CreateDiagnostic(
                    descriptor,
                    namespaceDeclaration.NamespaceKeyword.GetLocation(),
                    "Si el archivo no tiene usings, el namespace debe estar en la primera línea."));
            }

            return;
        }

        var lastUsing = root.Usings[root.Usings.Count - 1];
        var lastUsingLine = GetEndLine(lastUsing.GetLocation());

        ValidateSeparatedSection(
            ctx,
            descriptor,
            text,
            startLine: lastUsingLine + 1,
            endLine: namespaceLine - 1,
            diagnosticLocation: namespaceDeclaration.NamespaceKeyword.GetLocation(),
            invalidCountMessage: "Entre los usings y el namespace debe haber exactamente una línea en blanco o un bloque contiguo de comentarios/documentación XML sin líneas en blanco adicionales.",
            invalidWhitespaceMessage: "No debe haber líneas en blanco adicionales entre los usings y el namespace cuando hay comentarios o documentación XML.");
    }

    private static void AnalyzeSpacingAfterNamespace(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        FileScopedNamespaceDeclarationSyntax namespaceDeclaration,
        SourceText text)
    {
        var firstClass = GetFirstTopLevelClass(namespaceDeclaration);
        if (firstClass == null)
            return;

        var namespaceLine = GetStartLine(namespaceDeclaration.SemicolonToken.GetLocation());
        var firstClassLine = GetStartLine(firstClass.GetFirstToken().GetLocation());

        ValidateSeparatedSection(
            ctx,
            descriptor,
            text,
            startLine: namespaceLine + 1,
            endLine: firstClassLine - 1,
            diagnosticLocation: firstClass.Identifier.GetLocation(),
            invalidCountMessage: "Entre el namespace y la primera clase debe haber exactamente una línea en blanco o un bloque contiguo de comentarios/documentación XML sin líneas en blanco adicionales.",
            invalidWhitespaceMessage: "No debe haber líneas en blanco adicionales entre el namespace y la primera clase cuando hay comentarios o documentación XML.");
    }

    private static ClassDeclarationSyntax GetFirstTopLevelClass(FileScopedNamespaceDeclarationSyntax namespaceDeclaration)
    {
        for (var i = 0; i < namespaceDeclaration.Members.Count; i++)
        {
            var member = namespaceDeclaration.Members[i] as ClassDeclarationSyntax;
            if (member != null)
                return member;
        }

        return null;
    }

    private static void ValidateSeparatedSection(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        SourceText text,
        int startLine,
        int endLine,
        Location diagnosticLocation,
        string invalidCountMessage,
        string invalidWhitespaceMessage)
    {
        var lineCount = endLine - startLine + 1;

        if (lineCount <= 0)
        {
            ctx.ReportDiagnostic(CreateDiagnostic(
                descriptor,
                diagnosticLocation,
                invalidCountMessage));
            return;
        }

        // Válido: exactamente una línea vacía, o un bloque de comentarios sin líneas en blanco.
        if (lineCount == 1 && GetLineText(text, startLine).Length == 0)
            return;

        var commentLines = 0;
        for (var lineIndex = startLine; lineIndex <= endLine; lineIndex++)
        {
            if (LooksLikeCommentOrXmlDocumentationLine(GetLineText(text, lineIndex)))
                commentLines++;
        }

        if (commentLines == lineCount)
            return;

        // Hay comentarios mezclados con líneas en blanco, o una línea con solo espacios.
        var onlyWhitespaceLine = lineCount == 1 && string.IsNullOrWhiteSpace(GetLineText(text, startLine));

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            diagnosticLocation,
            commentLines > 0 || onlyWhitespaceLine ? invalidWhitespaceMessage : invalidCountMessage));
    }

    private static bool LooksLikeCommentOrXmlDocumentationLine(string lineText)
    {
        var trimmed = lineText.TrimStart();

        return trimmed.StartsWith("//", StringComparison.Ordinal)
            || trimmed.StartsWith("/*", StringComparison.Ordinal)
            || trimmed.StartsWith("*", StringComparison.Ordinal)
            || trimmed.StartsWith("*/", StringComparison.Ordinal)
            || trimmed.StartsWith("///", StringComparison.Ordinal);
    }

    private static string GetLineText(SourceText text, int lineIndex)
    {
        if (lineIndex < 0 || lineIndex >= text.Lines.Count)
            return string.Empty;

        var line = text.Lines[lineIndex];
        return text.ToString(line.Span);
    }

    private static int GetStartLine(Location location) => location.GetLineSpan().StartLinePosition.Line;

    private static int GetEndLine(Location location) => location.GetLineSpan().EndLinePosition.Line;
}