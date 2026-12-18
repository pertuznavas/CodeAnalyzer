using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using System.Linq;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R009 – Exige una línea en blanco antes de un atributo [...]
/// aplicado a un método o propiedad.
///
/// Excepciones (no se exige línea en blanco):
///   - El atributo es el primer miembro del tipo (justo después de {)
///   - Inmediatamente antes hay otro atributo apilado
///   - Inmediatamente antes hay un comentario /// o // SIEMPRE QUE ese
///     comentario tenga a su vez una línea en blanco antes
///   - Inmediatamente antes hay una directiva #region, #endregion, etc.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BlankLineBeforeAttributeRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R009;
    public override string Title => "Falta línea en blanco antes del atributo";
    public override string MessageFormat => "Se requiere una línea en blanco antes del atributo '[{0}]' en '{1}'. Agregue una línea vacía antes del atributo.";
    public override string Description =>
        "Para mejorar la legibilidad, los atributos aplicados a métodos y propiedades " +
        "deben estar precedidos por una línea en blanco, salvo que sea el primer " +
        "miembro del tipo, que haya otro atributo inmediatamente encima, un comentario " +
        "(que sí tenga línea en blanco antes), o una directiva #region/#endregion.";
    public override string Category => "Estilo";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxTreeAction(
            context,
            settings,
            ctx => AnalyzeTree(ctx, descriptor));
    }

    private static void AnalyzeTree(SyntaxTreeAnalysisContext ctx, DiagnosticDescriptor descriptor)
    {
        var root = ctx.Tree.GetRoot(ctx.CancellationToken);
        var text = ctx.Tree.GetText(ctx.CancellationToken);

        foreach (var node in root.DescendantNodes())
        {
            switch (node)
            {
                case MethodDeclarationSyntax method when method.AttributeLists.Count > 0:
                    CheckFirstAttributeList(method.AttributeLists[0], method, text, ctx, descriptor);
                    break;

                case PropertyDeclarationSyntax property when property.AttributeLists.Count > 0:
                    CheckFirstAttributeList(property.AttributeLists[0], property, text, ctx, descriptor);
                    break;
            }
        }
    }

    private static void CheckFirstAttributeList(
        AttributeListSyntax attrList,
        MemberDeclarationSyntax member,
        SourceText text,
        SyntaxTreeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var attrStart = attrList.GetLocation().SourceSpan.Start;
        var attrLine = text.Lines.GetLineFromPosition(attrStart).LineNumber;

        // Excepción 1: primer miembro del tipo
        if (IsFirstMemberInType(member))
            return;

        // Encontrar el primer bloque de líneas no vacías justo encima del atributo
        // y determinar si ese bloque es exento y si tiene línea en blanco antes.
        var analysisResult = AnalyzeLinesAbove(attrLine, text);

        switch (analysisResult)
        {
            case AboveContext.BlankLine:
                // Hay línea en blanco directamente encima → OK
                return;

            case AboveContext.ExemptWithBlankBefore:
                // Atributo apilado, comentario (/// o //) o directiva con línea en blanco
                // antes del bloque de comentarios → OK
                return;

            case AboveContext.ExemptWithoutBlankBefore:
                // Comentario // sin línea en blanco antes → se debe reportar
                // (el comentario no "transfiere" la obligación de la línea en blanco)
                break;

            case AboveContext.DirectiveAlwaysExempt:
                // #region/#endregion siempre exentos sin importar qué haya antes
                return;

            case AboveContext.StartOfBlock:
                // Justo después de { → primer miembro implícito
                return;
        }

        var firstName = attrList.Attributes.FirstOrDefault()?.Name.ToString() ?? "?";
        var memberName = GetMemberName(member);
        ctx.ReportDiagnostic(Diagnostic.Create(descriptor, attrList.GetLocation(), firstName, memberName));
    }

    // ── Clasificación del contexto superior ───────────────────────────────────

    private enum AboveContext
    {
        BlankLine,               // Línea en blanco directamente encima
        ExemptWithBlankBefore,   // Atributo/comentario/directiva con línea en blanco antes
        ExemptWithoutBlankBefore,// Comentario sin línea en blanco antes → NO exento
        DirectiveAlwaysExempt,   // #region / #endregion (siempre exentos)
        StartOfBlock,            // { o inicio de archivo
    }

    /// <summary>
    /// Sube línea a línea desde <paramref name="attrLineNumber"/> - 1
    /// y clasifica qué hay encima del atributo.
    /// </summary>
    private static AboveContext AnalyzeLinesAbove(int attrLineNumber, SourceText text)
    {
        if (attrLineNumber <= 0)
            return AboveContext.StartOfBlock;

        // Primera pasada: encontrar el bloque de líneas no vacías inmediatamente encima
        int firstNonBlank = -1;
        bool hasPrecedingBlank = false;

        for (int lineNum = attrLineNumber - 1; lineNum >= 0; lineNum--)
        {
            var content = text.ToString(text.Lines[lineNum].Span).Trim();

            if (content.Length == 0)
            {
                if (firstNonBlank < 0)
                {
                    // La línea inmediatamente encima es blanca
                    return AboveContext.BlankLine;
                }
                // Hay línea en blanco antes del bloque no-vacío que encontramos
                hasPrecedingBlank = true;
                break;
            }

            if (firstNonBlank < 0)
                firstNonBlank = lineNum;
        }

        if (firstNonBlank < 0)
            return AboveContext.StartOfBlock;

        // Clasificar el contenido del bloque no-vacío encima del atributo
        // Recorremos el bloque completo para ver de qué tipo son sus líneas
        for (int lineNum = firstNonBlank; lineNum >= 0; lineNum--)
        {
            var content = text.ToString(text.Lines[lineNum].Span).Trim();

            if (content.Length == 0)
                break;

            // Otro atributo apilado: siempre exento
            if (content.StartsWith("[", System.StringComparison.Ordinal))
                return hasPrecedingBlank
                    ? AboveContext.ExemptWithBlankBefore
                    : AboveContext.ExemptWithoutBlankBefore;

            // Directivas #region / #endregion: siempre exentas
            if (content.StartsWith("#", System.StringComparison.Ordinal))
                return AboveContext.DirectiveAlwaysExempt;

            // Comentario de documentación XML ///
            if (content.StartsWith("///", System.StringComparison.Ordinal))
                return hasPrecedingBlank
                    ? AboveContext.ExemptWithBlankBefore
                    : AboveContext.ExemptWithoutBlankBefore;

            // Comentario de línea //
            if (content.StartsWith("//", System.StringComparison.Ordinal))
                return hasPrecedingBlank
                    ? AboveContext.ExemptWithBlankBefore
                    : AboveContext.ExemptWithoutBlankBefore;

            // Abre llave — es el primer miembro del bloque
            if (content == "{")
                return AboveContext.StartOfBlock;

            // Cualquier otro código → no es exento
            break;
        }

        return hasPrecedingBlank ? AboveContext.BlankLine : AboveContext.ExemptWithoutBlankBefore;
    }

    private static bool IsFirstMemberInType(MemberDeclarationSyntax member)
    {
        if (member.Parent is not TypeDeclarationSyntax parentType)
            return false;

        var firstMember = parentType.Members
            .OfType<MemberDeclarationSyntax>()
            .FirstOrDefault(m => m is MethodDeclarationSyntax or PropertyDeclarationSyntax);

        return firstMember == member;
    }

    private static string GetMemberName(MemberDeclarationSyntax member) => member switch
    {
        MethodDeclarationSyntax m => m.Identifier.ValueText,
        PropertyDeclarationSyntax p => p.Identifier.ValueText,
        _ => "<member>",
    };
}