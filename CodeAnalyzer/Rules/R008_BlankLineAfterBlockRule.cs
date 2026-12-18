using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Linq;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R008 – Exige una línea en blanco después de un bloque cerrado con }
/// (método, if, for, foreach, while, do, switch, try/catch/finally, etc.)
/// o una directiva #endregion.
///
/// Excepciones:
///   - El siguiente token es } (cierre del bloque contenedor)
///   - El siguiente token es else, catch o finally
///   - El } pertenece a una lambda, método anónimo, inicializador de objeto/colección
///   - El } va seguido de ) o , (argumento lambda / expresión)
///   - Es el último token del archivo
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BlankLineAfterBlockRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R008;
    public override string Title => "Falta línea en blanco después del bloque";
    public override string MessageFormat => "Se requiere una línea en blanco después de '{0}'. Agregue una línea vacía antes del siguiente elemento.";
    public override string Description =>
        "Para mejorar la legibilidad, cada bloque cerrado con } o directiva #endregion " +
        "debe ir seguido de una línea en blanco, salvo que lo siguiente sea otro }, " +
        "una cláusula else/catch/finally, una expresión lambda/inicializador, o el fin del archivo.";
    public override string Category => "Estilo";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxTreeAction(
            context,
            settings,
            ctx => AnalyzeTree(ctx, descriptor));
    }

    // ── Análisis principal ─────────────────────────────────────────────────────

    private static void AnalyzeTree(SyntaxTreeAnalysisContext ctx, DiagnosticDescriptor descriptor)
    {
        var root = ctx.Tree.GetRoot(ctx.CancellationToken);
        // 1. Llaves de cierre de bloque
        foreach (var token in root.DescendantTokens().Where(token => token.IsKind(SyntaxKind.CloseBraceToken) && ShouldCheckCloseBrace(token))
        )
        {
            CheckBlankLineAfterToken(token, "}", ctx, descriptor);
        }

        // 2. Directivas #endregion (viven en la trivia de tokens)
        foreach (var token in root.DescendantTokens())
        {
            foreach (var trivia in token.LeadingTrivia)
            {
                if (trivia.IsKind(SyntaxKind.EndRegionDirectiveTrivia)
                    && trivia.GetStructure() is DirectiveTriviaSyntax directive)
                {
                    CheckBlankLineAfterEndRegion(token, directive, ctx, descriptor);
                }
            }
        }
    }

    // ── ¿Este } debe verificarse? ──────────────────────────────────────────────

    private static bool ShouldCheckCloseBrace(SyntaxToken closeBrace)
    {
        var parent = closeBrace.Parent;
        if (parent is null) return false;

        // Para bloques { } verificamos el PADRE del bloque para excluir lambdas,
        // inicializadores de objetos/colecciones, métodos anónimos, etc.
        if (parent is BlockSyntax block)
        {
            return block.Parent is
                MethodDeclarationSyntax or
                ConstructorDeclarationSyntax or
                DestructorDeclarationSyntax or
                OperatorDeclarationSyntax or
                ConversionOperatorDeclarationSyntax or
                AccessorDeclarationSyntax or
                LocalFunctionStatementSyntax or
                IfStatementSyntax or
                ElseClauseSyntax or
                ForStatementSyntax or
                ForEachStatementSyntax or
                WhileStatementSyntax or
                DoStatementSyntax or
                TryStatementSyntax or
                CatchClauseSyntax or
                FinallyClauseSyntax or
                UsingStatementSyntax or
                LockStatementSyntax or
                CheckedStatementSyntax;
            // Se excluyen intencionalmente: lambdas, métodos anónimos,
            // inicializadores de objeto/colección → no requieren línea en blanco
        }

        // Declaraciones de tipo y namespace
        return parent is
            NamespaceDeclarationSyntax or
            ClassDeclarationSyntax or
            StructDeclarationSyntax or
            InterfaceDeclarationSyntax or
            EnumDeclarationSyntax or
            RecordDeclarationSyntax;
    }

    // ── Verificación de } ──────────────────────────────────────────────────────

    private static void CheckBlankLineAfterToken(
        SyntaxToken token,
        string symbol,
        SyntaxTreeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var nextToken = token.GetNextToken(includeSkipped: true);

        if (nextToken.IsKind(SyntaxKind.EndOfFileToken) || nextToken == default)
            return;

        if (IsExemptNextToken(nextToken))
            return;

        // Excepción: el siguiente contenido visible es un #endregion o #region
        if (HasDirectiveInLeadingTrivia(nextToken))
            return;

        if (!HasBlankLineBetween(token, nextToken))
            ctx.ReportDiagnostic(Diagnostic.Create(descriptor, token.GetLocation(), symbol));
    }

    // ── Verificación de #endregion ─────────────────────────────────────────────

    private static void CheckBlankLineAfterEndRegion(
        SyntaxToken hostToken,
        DirectiveTriviaSyntax directive,
        SyntaxTreeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        // El token que lleva el #endregion como trivia ES el siguiente token real.
        // Buscamos si hay una línea en blanco entre el fin del #endregion y ese token.
        if (hostToken.IsKind(SyntaxKind.EndOfFileToken))
            return;

        // Excepciones: } cierra el bloque contenedor, no requiere línea en blanco
        if (IsExemptNextToken(hostToken))
            return;

        // Contar los EndOfLine que hay en el leading trivia del token huésped
        // ANTES de llegar al token en sí. Si hay >= 2, hay línea en blanco.
        int newlines = 0;
        bool pastDirective = false;

        foreach (var trivia in hostToken.LeadingTrivia)
        {
            if (!pastDirective)
            {
                if (trivia.GetStructure() == directive)
                    pastDirective = true;
                continue;
            }

            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
                newlines++;
        }

        // El #endregion ya termina en su propio \n (1 newline).
        // Se necesita 1 más para la línea en blanco.
        if (newlines < 1)
            ctx.ReportDiagnostic(Diagnostic.Create(
                descriptor, directive.GetLocation(), "#endregion"));
    }

    // ── Detección de línea en blanco ───────────────────────────────────────────

    /// <summary>
    /// Cuenta los EndOfLineTrivia en la trivia entre los dos tokens.
    /// Un } seguido de línea en blanco tiene: trailing \n del } + \n de la línea vacía.
    /// Por tanto necesitamos >= 2 newlines en total entre ambos tokens.
    /// </summary>
    private static bool HasBlankLineBetween(SyntaxToken token, SyntaxToken nextToken)
    {
        int newlines = token.TrailingTrivia.Count(trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia));
        foreach (var trivia in nextToken.LeadingTrivia)
        {
            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
                newlines++;
            // Parar cuando encontramos algo que no sea whitespace/newline/comment
            else if (!trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                  && !trivia.IsKind(SyntaxKind.SingleLineCommentTrivia)
                  && !trivia.IsKind(SyntaxKind.MultiLineCommentTrivia))
                break;
        }

        // 1 newline = fin de línea del }
        // 2 newlines = línea en blanco después del }
        return newlines >= 2;
    }

    // ── Directiva en trivia ────────────────────────────────────────────────────

    /// <summary>
    /// Devuelve true si el leading trivia del token contiene un #endregion o #region,
    /// lo que exime al } anterior de requerir línea en blanco.
    /// </summary>
    private static bool HasDirectiveInLeadingTrivia(SyntaxToken token)
    {
        if(token.LeadingTrivia.Any(trivia => trivia.IsKind(SyntaxKind.EndRegionDirectiveTrivia) || trivia.IsKind(SyntaxKind.RegionDirectiveTrivia)))
            return true;
        return false;
    }

    // ── Tokens que eximen del requisito ───────────────────────────────────────

    private static bool IsExemptNextToken(SyntaxToken token)
    {
        return token.IsKind(SyntaxKind.CloseBraceToken)       // } contenedor
            || token.IsKind(SyntaxKind.ElseKeyword)            // else
            || token.IsKind(SyntaxKind.CatchKeyword)           // catch
            || token.IsKind(SyntaxKind.FinallyKeyword)         // finally
            || token.IsKind(SyntaxKind.SemicolonToken)         // ;
            || (token.IsKind(SyntaxKind.WhileKeyword)          // } while (...); de un do...while
                && token.Parent is DoStatementSyntax)
            || token.IsKind(SyntaxKind.CloseParenToken)        // ) lambda como argumento
            || token.IsKind(SyntaxKind.CommaToken)             // , entre argumentos
            || token.IsKind(SyntaxKind.CloseBracketToken);     // ] fin de atributo/indexador
    }
}