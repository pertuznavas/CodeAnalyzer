using CodeAnalyzer.Base;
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
/// R032 – Los strings repetidos dentro del mismo módulo deben extraerse a constante o enum.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RepeatedStringsWithinModuleShouldBeExtractedRule : BaseAnalyzerRule
{
    private const int MinimumLiteralLength = 3;

    public override string RuleId => RuleIds.R032;
    public override string Title => "Strings repetidos dentro del mismo módulo";
    public override string MessageFormat =>
        "El string literal \"{0}\" se repite {1} veces dentro del módulo '{2}'. Extráigalo a una constante o enum.";
    public override string Description =>
        "Los strings literales repetidos dentro del mismo módulo dificultan mantenimiento y consistencia. " +
        "Cuando un mismo valor se repite, debe extraerse a una constante o enum.";
    public override string Category => "Skill";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);
        var gate = new object();
        var occurrencesByModuleAndLiteral = new Dictionary<string, Dictionary<string, List<StringLiteralOccurrence>>>(StringComparer.OrdinalIgnoreCase);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => CollectStringLiteral(ctx, occurrencesByModuleAndLiteral, gate),
            SyntaxKind.StringLiteralExpression);

        context.RegisterCompilationEndAction(ctx =>
        {
            List<Diagnostic> diagnostics;
            lock (gate)
            {
                diagnostics = BuildDiagnostics(occurrencesByModuleAndLiteral, descriptor);
            }

            foreach (var diagnostic in diagnostics)
                ctx.ReportDiagnostic(diagnostic);
        });
    }

    private static void CollectStringLiteral(
        SyntaxNodeAnalysisContext ctx,
        Dictionary<string, Dictionary<string, List<StringLiteralOccurrence>>> occurrencesByModuleAndLiteral,
        object gate)
    {
        var literal = (LiteralExpressionSyntax)ctx.Node;
        if (!TryCreateOccurrence(literal, out var occurrence))
            return;

        lock (gate)
        {
            if (!occurrencesByModuleAndLiteral.TryGetValue(occurrence.ModuleName, out var literalsByValue))
            {
                literalsByValue = new Dictionary<string, List<StringLiteralOccurrence>>(StringComparer.Ordinal);
                occurrencesByModuleAndLiteral[occurrence.ModuleName] = literalsByValue;
            }

            if (!literalsByValue.TryGetValue(occurrence.LiteralValue, out var occurrences))
            {
                occurrences = new List<StringLiteralOccurrence>();
                literalsByValue[occurrence.LiteralValue] = occurrences;
            }

            occurrences.Add(occurrence);
        }
    }

    private static bool TryCreateOccurrence(
        LiteralExpressionSyntax literal,
        out StringLiteralOccurrence occurrence)
    {
        occurrence = null!;

        var value = literal.Token.ValueText;
        if (!ShouldTrackLiteral(value))
            return false;

        var filePath = literal.SyntaxTree.FilePath;
        if (!TryGetModuleName(filePath, out var moduleName))
            return false;

        occurrence = new StringLiteralOccurrence(
            moduleName,
            value,
            literal.GetLocation(),
            IsAlreadyExtractedToConstant(literal));

        return true;
    }

    private static bool ShouldTrackLiteral(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        if (value!.Length < MinimumLiteralLength)
            return false;

        return value.Any(char.IsLetterOrDigit);
    }

    private static bool TryGetModuleName(string? filePath, out string moduleName)
    {
        moduleName = string.Empty;
        if (string.IsNullOrWhiteSpace(filePath))
            return false;

        var normalized = filePath!.Replace('\\', '/');
        var modulesIndex = normalized.IndexOf("/Modules/", StringComparison.OrdinalIgnoreCase);
        if (modulesIndex < 0)
        {
            if (!normalized.StartsWith("Modules/", StringComparison.OrdinalIgnoreCase))
                return false;

            modulesIndex = -1;
        }

        var moduleStart = modulesIndex + "/Modules/".Length;
        var relativePath = normalized.Substring(moduleStart);
        var separatorIndex = relativePath.IndexOf('/');
        if (separatorIndex <= 0)
            return false;

        moduleName = relativePath.Substring(0, separatorIndex);
        return !string.IsNullOrWhiteSpace(moduleName);
    }

    private static bool IsAlreadyExtractedToConstant(LiteralExpressionSyntax literal)
    {
        foreach (var ancestor in literal.Ancestors())
        {
            switch (ancestor)
            {
                case VariableDeclaratorSyntax variableDeclarator
                    when variableDeclarator.Parent?.Parent is FieldDeclarationSyntax fieldDeclaration
                         && fieldDeclaration.Modifiers.Any(SyntaxKind.ConstKeyword):
                    return true;

                case VariableDeclaratorSyntax variableDeclarator
                    when variableDeclarator.Parent?.Parent is LocalDeclarationStatementSyntax localDeclaration
                         && localDeclaration.Modifiers.Any(SyntaxKind.ConstKeyword):
                    return true;

                case PropertyDeclarationSyntax propertyDeclaration
                    when propertyDeclaration.ExpressionBody is not null
                         && propertyDeclaration.Modifiers.Any(SyntaxKind.ConstKeyword):
                    return true;
            }
        }

        return false;
    }

    private static List<Diagnostic> BuildDiagnostics(
        Dictionary<string, Dictionary<string, List<StringLiteralOccurrence>>> occurrencesByModuleAndLiteral,
        DiagnosticDescriptor descriptor)
    {
        var diagnostics = new List<Diagnostic>();

        foreach (var moduleEntry in occurrencesByModuleAndLiteral)
        {
            var moduleName = moduleEntry.Key;
            var literalsByValue = moduleEntry.Value;

            foreach (var literalEntry in literalsByValue)
            {
                var literalValue = literalEntry.Key;
                var occurrences = literalEntry.Value;

                if (occurrences.Count < 2)
                    continue;

                foreach (var occurrence in occurrences.Where(item => !item.IsConstantExtraction))
                {
                    diagnostics.Add(CreateDiagnostic(
                        descriptor,
                        occurrence.Location,
                        literalValue,
                        occurrences.Count,
                        moduleName));
                }
            }
        }

        return diagnostics;
    }

    private sealed class StringLiteralOccurrence
    {
        public StringLiteralOccurrence(
            string moduleName,
            string literalValue,
            Location location,
            bool isConstantExtraction)
        {
            ModuleName = moduleName;
            LiteralValue = literalValue;
            Location = location;
            IsConstantExtraction = isConstantExtraction;
        }

        public string ModuleName { get; }

        public string LiteralValue { get; }

        public Location Location { get; }

        public bool IsConstantExtraction { get; }
    }
}
