using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System;
using System.Collections.Generic;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R002 – Los métodos async o que retornan Task/ValueTask deben terminar con el sufijo "Async".
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AsyncMethodNamingRule : BaseAnalyzerRule
{
    // ── Metadatos ──────────────────────────────────────────────────────────────

    public override string RuleId => RuleIds.R002;
    public override string Title => "Método asíncrono sin sufijo 'Async'";
    public override string MessageFormat => "El método '{0}' es asíncrono o retorna una tarea y debe terminar con el sufijo 'Async'.";
    public override string Description => "Por convención, los métodos que son async o retornan Task/ValueTask deben terminar en 'Async' para comunicar claramente al llamador que la operación es asíncrona.";
    public override string Category => "Nomenclatura";

    // ── Nombres de tipos asíncronos reconocidos ────────────────────────────────

    private static readonly HashSet<string> AsyncReturnTypes = new(StringComparer.Ordinal)
    {
        "Task",
        "ValueTask",
        "Task`1",      // Task<T>
        "ValueTask`1", // ValueTask<T>
    };

    // ── Registro de acciones ───────────────────────────────────────────────────

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeMethod(ctx, descriptor),
            SyntaxKind.MethodDeclaration);
    }

    // ── Análisis ───────────────────────────────────────────────────────────────

    private static void AnalyzeMethod(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var method = (MethodDeclarationSyntax)ctx.Node;
        var name = method.Identifier.ValueText;

        // Ya cumple la convención
        if (name.EndsWith("Async", StringComparison.Ordinal))
            return;

        // Excluir: métodos de interfaz/override en jerarquías externas,
        // métodos de test, constructores (no aplica), Main implícito
        if (IsExempt(method, ctx))
            return;

        var isAsync = method.Modifiers.Any(SyntaxKind.AsyncKeyword);
        var returnsTask = ReturnsTaskType(method, ctx);

        if (isAsync || returnsTask)
            ctx.ReportDiagnostic(Diagnostic.Create(descriptor, method.Identifier.GetLocation(), name));
    }

    // ── Helpers ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Verifica si el tipo de retorno declarado es Task, Task&lt;T&gt;,
    /// ValueTask o ValueTask&lt;T&gt; usando el modelo semántico.
    /// </summary>
    private static bool ReturnsTaskType(
        MethodDeclarationSyntax method,
        SyntaxNodeAnalysisContext ctx)
    {
        var symbol = ctx.SemanticModel.GetDeclaredSymbol(method);
        if (symbol is null)
            return false;

        var returnType = symbol.ReturnType;

        // Comparar por nombre de metadata para soportar tanto Task como Task<T>
        return AsyncReturnTypes.Contains(returnType.MetadataName)
               && IsFromSystemThreadingTasks(returnType);
    }

    private static bool IsFromSystemThreadingTasks(ITypeSymbol type)
    {
        var ns = type.ContainingNamespace?.ToDisplayString();
        return ns == "System.Threading.Tasks";
    }

    /// <summary>
    /// Exime métodos que no deben renombrarse:
    /// - Overrides de clases base externas (no podemos cambiar el nombre)
    /// - Implementaciones explícitas de interfaz
    /// - Métodos de evento (event handlers): void Foo(object sender, EventArgs e)
    /// - Punto de entrada: Main / MainAsync
    /// </summary>
    private static bool IsExempt(MethodDeclarationSyntax method, SyntaxNodeAnalysisContext ctx)
    {
        var symbol = ctx.SemanticModel.GetDeclaredSymbol(method);
        if (symbol is null)
            return true;

        // Override cuya declaración original no tiene el sufijo (API externa)
        if (symbol.IsOverride)
        {
            var overridden = symbol.OverriddenMethod;
            if (overridden is not null &&
                !overridden.Name.EndsWith("Async", StringComparison.Ordinal))
                return true;
        }

        // Implementación explícita de interfaz
        if (symbol.ExplicitInterfaceImplementations.Length > 0)
            return true;

        // Implementación implícita de un miembro de interfaz que no termina en Async
        foreach (var iface in symbol.ContainingType.AllInterfaces)
        {
            foreach (var member in iface.GetMembers(symbol.Name))
            {
                if (symbol.ContainingType
                    .FindImplementationForInterfaceMember(member) is IMethodSymbol impl
                    && SymbolEqualityComparer.Default.Equals(impl, symbol)
                    && !member.Name.EndsWith("Async", StringComparison.Ordinal))
                    return true;
            }
        }

        // Punto de entrada
        if (symbol.Name is "Main" or "MainAsync")
            return true;

        return false;
    }
}