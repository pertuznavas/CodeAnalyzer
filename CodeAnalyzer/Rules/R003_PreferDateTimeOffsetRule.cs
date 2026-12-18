using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Linq;
using System;
using System.Collections.Generic;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R003 – Prohíbe el uso de <see cref="System.DateTime"/> y <see cref="System.DateOnly"/>.
/// Siempre se debe usar <see cref="System.DateTimeOffset"/> para evitar ambigüedades de zona horaria.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PreferDateTimeOffsetRule : BaseAnalyzerRule
{
    // ── Metadatos ──────────────────────────────────────────────────────────────

    public override string RuleId => RuleIds.R003;
    public override string Title => "Usar DateTimeOffset en lugar de DateTime o DateOnly";
    public override string MessageFormat => "Use 'DateTimeOffset' en lugar de '{0}'. DateTime y DateOnly no almacenan información de zona horaria y pueden causar bugs sutiles.";
    public override string Description => "DateTime y DateOnly omiten la zona horaria, lo que puede producir comportamientos incorrectos en aplicaciones distribuidas o con usuarios en múltiples zonas. DateTimeOffset almacena el offset y elimina la ambigüedad.";
    public override string Category => "Nomenclatura";

    // ── Tipos prohibidos (nombre de metadata) ──────────────────────────────────

    private static readonly HashSet<string> ForbiddenTypes = new(StringComparer.Ordinal)
    {
        "DateTime",
        "DateOnly",
    };

    // ── Registro ───────────────────────────────────────────────────────────────

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        // Cubre: declaraciones de tipo, parámetros, propiedades, campos,
        // retornos de métodos, variables locales, casts, typeof, default(T)
        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeTypeName(ctx, descriptor),
            SyntaxKind.IdentifierName,
            SyntaxKind.QualifiedName);
    }

    // ── Análisis ───────────────────────────────────────────────────────────────

    private static void AnalyzeTypeName(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        // Solo nos interesan nodos que se usan como tipos
        if (!IsUsedAsType(ctx.Node))
            return;

        // Resolver el símbolo para distinguir System.DateTime de un tipo
        // propio que casualmente se llame "DateTime"
        // GetTypeInfo no resuelve el nombre del tipo dentro de 'new DateTime(...)'; GetSymbolInfo sí.
        var typeInfo = ctx.SemanticModel.GetTypeInfo(ctx.Node);
        var type = ctx.SemanticModel.GetSymbolInfo(ctx.Node).Symbol as ITypeSymbol
            ?? typeInfo.Type
            ?? typeInfo.ConvertedType;

        if (type is null || type.Kind == SymbolKind.ErrorType)
            return;

        if (!ForbiddenTypes.Contains(type.MetadataName))
            return;

        if (type.ContainingNamespace?.ToDisplayString() != "System")
            return;

        // Evitar reportar el nodo hijo cuando ya se reportó el padre (QualifiedName)
        // Ej: "System.DateTime" → solo reportar una vez
        if (ctx.Node is IdentifierNameSyntax && ctx.Node.Parent is QualifiedNameSyntax qn
            && qn.Right == ctx.Node && IsUsedAsType(qn))
            return;

        // 'var d = new DateTime(...)': se reporta el tipo explícito del 'new', no el 'var'.
        if (IsVarWithExplicitObjectCreation(ctx.Node))
            return;

        ctx.ReportDiagnostic(Diagnostic.Create(descriptor, ctx.Node.GetLocation(), type.Name));
    }

    private static bool IsVarWithExplicitObjectCreation(SyntaxNode node)
        => node is IdentifierNameSyntax { IsVar: true }
           && node.Parent is VariableDeclarationSyntax declaration
           && declaration.Variables.All(variable =>
               variable.Initializer?.Value is ObjectCreationExpressionSyntax);

    // ── Helpers ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Determina si un nodo de sintaxis está siendo usado como un tipo
    /// (no como un identificador de variable o miembro).
    /// </summary>
    private static bool IsUsedAsType(SyntaxNode node) => node.Parent switch
    {
        // Variable local: DateTime x = ...
        VariableDeclarationSyntax => true,
        // Parámetro: void Foo(DateTime d)
        ParameterSyntax => true,
        // Tipo de retorno: DateTime GetDate()
        MethodDeclarationSyntax m when m.ReturnType == node => true,
        // Propiedad: 'public DateTime Date { get; }'
        PropertyDeclarationSyntax p when p.Type == node => true,
        // Campo: 'private DateTime _date;'
        FieldDeclarationSyntax => true,
        // Cast: (DateTime)obj
        CastExpressionSyntax c when c.Type == node => true,
        // typeof(DateTime)
        TypeOfExpressionSyntax t when t.Type == node => true,
        // default(DateTime)
        DefaultExpressionSyntax d when d.Type == node => true,
        // Argumento de tipo genérico: List<DateTime>
        TypeArgumentListSyntax => true,
        // Restricción de tipo genérico: where T : DateTime
        TypeConstraintSyntax => true,
        // new DateTime(...)
        ObjectCreationExpressionSyntax o when o.Type == node => true,
        // Tipo base / interfaz implementada
        BaseTypeSyntax => true,
        // Qualified name padre: System.DateTime
        QualifiedNameSyntax qn when qn.Right == node => IsUsedAsType(qn),
        _ => false,
    };
}