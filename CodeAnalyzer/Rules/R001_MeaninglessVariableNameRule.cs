using CodeAnalyzer.Base;
using CodeAnalyzer.Common;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R001 – Prohíbe nombres de variables sin significado:
/// letras solas (x, y, z, i, j, k, …) o combinaciones sin sentido (abc, xyz, tmp, foo, bar…).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MeaninglessVariableNameRule : BaseAnalyzerRule
{
    // ── Metadatos ──────────────────────────────────────────────────────────────

    public override string RuleId => RuleIds.R001;
    public override string Title => "Nombre de variable sin significado";
    public override string MessageFormat => "La variable '{0}' tiene un nombre poco descriptivo. Use un nombre que exprese su propósito.";
    public override string Description => "Los nombres de variables de una sola letra o combinaciones sin sentido dificultan la lectura y mantenimiento del código.";
    public override string Category => "Nomenclatura";

    /// <summary>
    /// Nombres de parámetros que son convención establecida del framework .NET,
    /// ASP.NET Core, event handlers, operadores, etc.
    /// Se respetan siempre que el método sea override, implementación de interfaz
    /// u operador (contextos donde el nombre lo dicta el contrato externo).
    /// </summary>
    private static readonly HashSet<string> FrameworkConventionParameterNames = new(StringComparer.OrdinalIgnoreCase)
    {
        // System.Object overrides
        "obj",                      // bool Equals(object? obj)
        "other",                    // IEquatable<T>.Equals(T other), IComparable<T>.CompareTo(T other)

        // Operadores de comparación y conversión
        "left", "right",            // operator +(Left left, Right right)
        "value",                    // implicit/explicit operator T(Source value)
        "source",                   // implicit operator T(Source source)

        // IComparer / Comparison delegates
        "x", "y",                   // int Compare(T x, T y)

        // Event handlers
        "sender",                   // void Handler(object sender, EventArgs e)

        // IDisposable
        "disposing",                // protected virtual void Dispose(bool disposing)

        // IFormattable / ISpanFormattable
        "format", "formatProvider",

        // ISerializable
        "info", "context",          // GetObjectData(SerializationInfo info, StreamingContext context)

        // ASP.NET Core middleware / startup
        "next",                     // RequestDelegate next
        "services",                 // void ConfigureServices(IServiceCollection services)
        "app",                      // void Configure(IApplicationBuilder app)
        "options",                  // Configure<T>(IOptions<T> options)

        // MVC / Filters
        "context",                  // OnActionExecuting(ActionExecutingContext context)

        // Visitor pattern y Roslyn
        "node",                     // Visit(SyntaxNode node)
        "compilation",              // Initialize(GeneratorInitializationContext compilation)

        // Testing helpers con firma fija
        "expected", "actual",
    };

    // ── Registro de acciones ───────────────────────────────────────────────────

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);
        var forbiddenNames = BuildForbiddenNames(settings);

        // Variables locales
        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeLocalDeclaration(ctx, descriptor, forbiddenNames),
            SyntaxKind.LocalDeclarationStatement);

        // Parámetros de métodos
        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeParameter(ctx, descriptor, forbiddenNames),
            SyntaxKind.Parameter);

        // Variables de foreach
        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeForeachVariable(ctx, descriptor, forbiddenNames),
            SyntaxKind.ForEachStatement);
    }

    // ── Análisis ───────────────────────────────────────────────────────────────

    private static void AnalyzeLocalDeclaration(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        HashSet<string> forbiddenNames)
    {
        var declaration = (LocalDeclarationStatementSyntax)ctx.Node;
        foreach (var (variable, name) in from variable in declaration.Declaration.Variables
                                         let name = variable.Identifier.ValueText
                                         where MeaninglessNameRuleSupport.IsMeaningless(
                                             name,
                                             allowLoopCounters: IsInsideForLoop(declaration),
                                             forbiddenNames)
                                         select (variable, name))
        {
            ctx.ReportDiagnostic(CreateDiagnostic(descriptor, variable.Identifier.GetLocation(), name));
        }
    }

    private static void AnalyzeParameter(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        HashSet<string> forbiddenNames)
    {
        var parameter = (ParameterSyntax)ctx.Node;
        var name = parameter.Identifier.ValueText;

        // Permitir nombres dictados por el framework en métodos cuyo contrato es externo:
        //   - override  → el nombre lo fija la clase base (p. ej. Equals(object? obj))
        //   - implementación explícita de interfaz → nombre fijado por la interfaz
        //   - sobrecarga de operador → convención del lenguaje (left, right, value…)
        if (IsFrameworkContextParameter(parameter, name))
            return;

        // Permitir la firma clásica de event handlers: (object sender, EventArgs e)
        // o variantes cuyo segundo parámetro derive de EventArgs.
        if (IsEventHandlerParameter(ctx, parameter, name))
            return;

        if (MeaninglessNameRuleSupport.IsMeaningless(name, allowLoopCounters: false, forbiddenNames))
            ctx.ReportDiagnostic(CreateDiagnostic(descriptor, parameter.Identifier.GetLocation(), name));
    }

    private static void AnalyzeForeachVariable(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        HashSet<string> forbiddenNames)
    {
        var forEach = (ForEachStatementSyntax)ctx.Node;
        var name = forEach.Identifier.ValueText;

        // Permitir variable de foreach de una letra cuando el cuerpo es corto (≤ 3 líneas)
        if (name.Length == 1 && IsShortBody(forEach.Statement))
            return;

        if (MeaninglessNameRuleSupport.IsMeaningless(name, allowLoopCounters: true, forbiddenNames))
            ctx.ReportDiagnostic(CreateDiagnostic(descriptor, forEach.Identifier.GetLocation(), name));
    }

    private static bool IsInsideForLoop(SyntaxNode node) =>
        node.Parent?.Parent is ForStatementSyntax;

    private static HashSet<string> BuildForbiddenNames(AnalyzerSettings settings)
    {
        var options = AnalyzerConfigurationLoader.GetRuleOptions<MeaninglessNameRuleOptions>(settings, RuleIds.R001);
        return MeaninglessNameRuleSupport.BuildForbiddenNames(settings, options);
    }

    private static bool IsShortBody(StatementSyntax statement)
    {
        var lines = statement.GetText().Lines.Count;
        return lines <= 5;
    }

    // ── Excepciones de contexto de framework ──────────────────────────────────

    /// <summary>
    /// Devuelve true cuando el parámetro vive en un contexto donde el nombre
    /// lo dicta un contrato externo (framework, clase base, interfaz o lenguaje),
    /// siempre que además el nombre sea una convención reconocida del framework.
    /// </summary>
    private static bool IsFrameworkContextParameter(ParameterSyntax parameter, string name)
    {
        // El nombre debe estar en la lista de convenciones conocidas del framework.
        // Si no está, no aplicamos la excepción aunque el método sea override.
        if (!FrameworkConventionParameterNames.Contains(name))
            return false;

        return IsOverrideMethod(parameter)
            || IsExplicitInterfaceImplementation(parameter)
            || IsOperatorOverload(parameter);
    }

    /// <summary>
    /// Permite la firma estándar de event handlers de .NET:
    /// <c>void Handler(object sender, EventArgs e)</c> y variantes donde el
    /// segundo parámetro deriva de <see cref="EventArgs"/>.
    /// </summary>
    private static bool IsEventHandlerParameter(
        SyntaxNodeAnalysisContext ctx,
        ParameterSyntax parameter,
        string name)
    {
        if (!name.Equals("sender", StringComparison.OrdinalIgnoreCase)
            && !name.Equals("e", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (parameter.Parent is not ParameterListSyntax parameterList
            || parameterList.Parameters.Count != 2)
        {
            return false;
        }

        var senderParameter = parameterList.Parameters[0];
        var eventArgsParameter = parameterList.Parameters[1];

        if (!senderParameter.Identifier.ValueText.Equals("sender", StringComparison.OrdinalIgnoreCase)
            || !eventArgsParameter.Identifier.ValueText.Equals("e", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var senderType = senderParameter.Type is null
            ? null
            : ctx.SemanticModel.GetTypeInfo(senderParameter.Type).Type;

        if (senderType?.SpecialType != SpecialType.System_Object)
            return false;

        return IsEventArgsType(ctx, eventArgsParameter.Type);
    }

    private static bool IsEventArgsType(SyntaxNodeAnalysisContext ctx, TypeSyntax? typeSyntax)
    {
        if (typeSyntax is null)
            return false;

        var type = ctx.SemanticModel.GetTypeInfo(typeSyntax).Type;
        if (type is not null)
            return InheritsFrom(type, nameof(EventArgs));

        return typeSyntax switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText.EndsWith(nameof(EventArgs), StringComparison.Ordinal),
            QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText.EndsWith(nameof(EventArgs), StringComparison.Ordinal),
            AliasQualifiedNameSyntax aliasQualified => aliasQualified.Name.Identifier.ValueText.EndsWith(nameof(EventArgs), StringComparison.Ordinal),
            _ => false
        };
    }

    private static bool InheritsFrom(ITypeSymbol typeSymbol, string baseTypeName)
    {
        for (var current = typeSymbol; current is not null; current = current.BaseType)
        {
            if (current.Name.Equals(baseTypeName, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    /// <summary>
    /// El parámetro pertenece a un método marcado con <c>override</c>.
    /// Ejemplo: <c>public override bool Equals(object? obj)</c>
    /// </summary>
    private static bool IsOverrideMethod(ParameterSyntax parameter)
    {
        var method = parameter.Ancestors()
            .OfType<MethodDeclarationSyntax>()
            .FirstOrDefault();

        return method is not null
            && method.Modifiers.Any(SyntaxKind.OverrideKeyword);
    }

    /// <summary>
    /// El parámetro pertenece a una implementación explícita de interfaz.
    /// Ejemplo: <c>void IDisposable.Dispose()</c> o cualquier método con
    /// <c>ExplicitInterfaceSpecifier</c>.
    /// </summary>
    private static bool IsExplicitInterfaceImplementation(ParameterSyntax parameter)
    {
        var method = parameter.Ancestors()
            .OfType<MethodDeclarationSyntax>()
            .FirstOrDefault();

        return method?.ExplicitInterfaceSpecifier is not null;
    }

    /// <summary>
    /// El parámetro pertenece a una sobrecarga de operador o conversión implícita/explícita.
    /// Ejemplo: <c>public static implicit operator Dto(Entity value)</c>
    ///          <c>public static MyType operator +(MyType left, MyType right)</c>
    /// </summary>
    private static bool IsOperatorOverload(ParameterSyntax parameter) =>
        parameter.Ancestors()
            .Any(a => a is OperatorDeclarationSyntax or ConversionOperatorDeclarationSyntax);
}
