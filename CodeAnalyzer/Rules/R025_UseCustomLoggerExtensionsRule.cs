using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CodeAnalyzer.Rules;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UseCustomLoggerExtensionsRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R025;
    public override string Title => "Debe usar extensiones personalizadas del logger";
    public override string MessageFormat => "No use '{0}'. Use '{1}' en su lugar.";
    public override string Description => "Debe usarse Info, Warn, Error y Crit en lugar de LogInformation, LogWarning, LogError y LogCritical.";
    public override string Category => "Convención";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeInvocation(ctx, descriptor),
            SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeInvocation(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        if (ctx.Node is not InvocationExpressionSyntax invocation)
            return;

        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess)
            return;

        var methodName = memberAccess.Name.Identifier.ValueText;
        var replacement = GetReplacement(methodName);
        if (replacement is null)
            return;

        var symbol = ctx.SemanticModel.GetSymbolInfo(invocation).Symbol as IMethodSymbol;
        if (symbol is null)
            return;

        if (!IsMicrosoftLoggerCall(symbol))
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            memberAccess.Name.GetLocation(),
            methodName,
            replacement));
    }

    private static string? GetReplacement(string methodName) => methodName switch
    {
        "LogInformation" => "Info",
        "LogWarning" => "Warn",
        "LogError" => "Error",
        "LogCritical" => "Crit",
        _ => null
    };

    private static bool IsMicrosoftLoggerCall(IMethodSymbol methodSymbol)
    {
        var containingType = methodSymbol.ContainingType;
        if (containingType is not null &&
            containingType.Name == "LoggerExtensions" &&
            containingType.ContainingNamespace?.ToDisplayString() == "Microsoft.Extensions.Logging")
        {
            return true;
        }

        return false;
    }
}