using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Generic;
using System.Linq;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R033 - Los tipos sin referencias deben eliminarse.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnusedNamedTypeRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R033;
    public override string Title => "Tipo sin referencias";
    public override string MessageFormat => "{0} '{1}' no tiene referencias dentro del ensamblado y debe eliminarse.";
    public override string Description =>
        "Detecta clases, interfaces, records y structs que no tienen referencias " +
        "reales dentro de la compilacion actual. Se excluyen contenedores de extension methods " +
        "y posibles entry points para reducir falsos positivos. El reporte de tipos publicos " +
        "es configurable mediante RuleOptions.";
    public override string Category => "Arquitectura";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        if (!IsExplicitlyConfigured(settings))
            return;

        var descriptor = GetDescriptor(settings);
        var options = AnalyzerConfigurationLoader.GetRuleOptions<UnusedNamedTypeRuleOptions>(settings, RuleId);
        var gate = new object();
        var candidates = new Dictionary<INamedTypeSymbol, CandidateInfo>(SymbolEqualityComparer.Default);
        var referencedTypes = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => CollectCandidate(ctx, settings, options, candidates, gate),
            SyntaxKind.ClassDeclaration,
            SyntaxKind.InterfaceDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.RecordDeclaration,
            SyntaxKind.RecordStructDeclaration);

        context.RegisterSyntaxNodeAction(
            ctx => CollectReference(ctx, referencedTypes, gate),
            SyntaxKind.IdentifierName,
            SyntaxKind.GenericName,
            SyntaxKind.QualifiedName,
            SyntaxKind.AliasQualifiedName);

        context.RegisterCompilationEndAction(ctx =>
        {
            List<Diagnostic> diagnostics;
            lock (gate)
            {
                diagnostics = BuildDiagnostics(candidates, referencedTypes, descriptor);
            }

            foreach (var diagnostic in diagnostics)
                ctx.ReportDiagnostic(diagnostic);
        });
    }

    private bool IsExplicitlyConfigured(AnalyzerSettings settings)
    {
        return settings.Rules.Any(rule => rule.RuleId == RuleId);
    }

    private static void CollectCandidate(
        SyntaxNodeAnalysisContext ctx,
        AnalyzerSettings settings,
        UnusedNamedTypeRuleOptions options,
        Dictionary<INamedTypeSymbol, CandidateInfo> candidates,
        object gate)
    {
        if (ctx.Node is not TypeDeclarationSyntax declaration)
            return;

        var symbol = ctx.SemanticModel.GetDeclaredSymbol(declaration, ctx.CancellationToken)?.OriginalDefinition;
        if (!ShouldTrackCandidate(symbol, options))
            return;

        lock (gate)
        {
            if (!candidates.ContainsKey(symbol!))
            {
                candidates.Add(symbol!, new CandidateInfo(
                    declaration.Identifier.GetLocation(),
                    GetTypeLabel(declaration)));
            }
        }
    }

    private static void CollectReference(
        SyntaxNodeAnalysisContext ctx,
        HashSet<INamedTypeSymbol> referencedTypes,
        object gate)
    {
        var referencedType = TryResolveReferencedType(ctx);
        if (referencedType is null)
            return;

        if (IsReferenceInsideOwnDeclaration(referencedType, ctx.Node, ctx.CancellationToken))
            return;

        lock (gate)
        {
            referencedTypes.Add(referencedType);
        }
    }

    private static List<Diagnostic> BuildDiagnostics(
        Dictionary<INamedTypeSymbol, CandidateInfo> candidates,
        HashSet<INamedTypeSymbol> referencedTypes,
        DiagnosticDescriptor descriptor)
    {
        var diagnostics = new List<Diagnostic>();

        foreach (var candidate in candidates.OrderBy(item => item.Key.Name))
        {
            if (referencedTypes.Contains(candidate.Key))
                continue;

            diagnostics.Add(CreateDiagnostic(
                descriptor,
                candidate.Value.Location,
                candidate.Value.TypeLabel,
                candidate.Key.Name));
        }

        return diagnostics;
    }

    private static INamedTypeSymbol? TryResolveReferencedType(SyntaxNodeAnalysisContext ctx)
    {
        var symbolInfo = ctx.SemanticModel.GetSymbolInfo(ctx.Node, ctx.CancellationToken);
        var symbol = symbolInfo.Symbol ?? symbolInfo.CandidateSymbols.FirstOrDefault();
        return NormalizeToNamedType(symbol);
    }

    private static INamedTypeSymbol? NormalizeToNamedType(ISymbol? symbol)
    {
        return symbol switch
        {
            INamedTypeSymbol namedType => namedType.OriginalDefinition,
            IMethodSymbol { MethodKind: MethodKind.Constructor } constructor => constructor.ContainingType?.OriginalDefinition,
            IAliasSymbol alias => NormalizeToNamedType(alias.Target),
            _ => null
        };
    }

    private static bool ShouldTrackCandidate(
        INamedTypeSymbol? symbol,
        UnusedNamedTypeRuleOptions options)
    {
        if (symbol is null || symbol.IsImplicitlyDeclared)
            return false;

        if (symbol.TypeKind is not (TypeKind.Class or TypeKind.Interface or TypeKind.Struct))
            return false;

        if (!options.ReportPublicTypes && symbol.DeclaredAccessibility == Accessibility.Public)
            return false;

        if (ContainsEntryPointMethod(symbol))
            return false;

        if (ContainsExtensionMethod(symbol))
            return false;

        return true;
    }

    private static bool ContainsEntryPointMethod(INamedTypeSymbol symbol)
    {
        return symbol.GetMembers("Main")
            .OfType<IMethodSymbol>()
            .Any(method => method.IsStatic && method.MethodKind == MethodKind.Ordinary);
    }

    private static bool ContainsExtensionMethod(INamedTypeSymbol symbol)
    {
        return symbol.GetMembers()
            .OfType<IMethodSymbol>()
            .Any(method => method.IsExtensionMethod);
    }

    private static bool IsReferenceInsideOwnDeclaration(
        INamedTypeSymbol symbol,
        SyntaxNode referenceNode,
        System.Threading.CancellationToken cancellationToken)
    {
        foreach (var syntaxReference in symbol.DeclaringSyntaxReferences)
        {
            var declaration = syntaxReference.GetSyntax(cancellationToken);
            if (!ReferenceEquals(declaration.SyntaxTree, referenceNode.SyntaxTree))
                continue;

            if (declaration.FullSpan.Contains(referenceNode.Span))
                return true;
        }

        return false;
    }

    private static string GetTypeLabel(TypeDeclarationSyntax declaration)
    {
        return declaration switch
        {
            RecordDeclarationSyntax recordDeclaration when recordDeclaration.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) => "El record struct",
            RecordDeclarationSyntax => "El record",
            ClassDeclarationSyntax => "La clase",
            InterfaceDeclarationSyntax => "La interfaz",
            StructDeclarationSyntax => "El struct",
            _ => "El tipo"
        };
    }

    private sealed class CandidateInfo(Location location, string typeLabel)
    {
        public Location Location { get; } = location;
        public string TypeLabel { get; } = typeLabel;
    }

    private sealed class UnusedNamedTypeRuleOptions
    {
        public bool ReportPublicTypes { get; set; } = true;
    }
}
