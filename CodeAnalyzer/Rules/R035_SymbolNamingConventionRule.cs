using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System;
using System.Linq;

namespace CodeAnalyzer.Rules;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SymbolNamingConventionRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R035;
    public override string Title => "Símbolo con convención de nombre inválida";
    public override string MessageFormat => "El símbolo '{0}' debe usar la convención '{1}'.";
    public override string Description => "Aplica PascalCase, camelCase y _camelCase según el tipo de símbolo, y rechaza siglas en mayúscula sostenida como requestDTO o RequestDTO.";
    public override string Category => "Nomenclatura";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeNamedType(ctx, descriptor),
            SyntaxKind.ClassDeclaration,
            SyntaxKind.RecordDeclaration,
            SyntaxKind.InterfaceDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.EnumDeclaration);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeMethod(ctx, descriptor),
            SyntaxKind.MethodDeclaration,
            SyntaxKind.LocalFunctionStatement);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeProperty(ctx, descriptor),
            SyntaxKind.PropertyDeclaration);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeEvent(ctx, descriptor),
            SyntaxKind.EventDeclaration);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeVariableDeclarator(ctx, descriptor),
            SyntaxKind.VariableDeclarator);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeParameter(ctx, descriptor),
            SyntaxKind.Parameter);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeEnumMember(ctx, descriptor),
            SyntaxKind.EnumMemberDeclaration);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeNamespace(ctx, descriptor),
            SyntaxKind.NamespaceDeclaration,
            SyntaxKind.FileScopedNamespaceDeclaration);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeForEach(ctx, descriptor),
            SyntaxKind.ForEachStatement);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeCatch(ctx, descriptor),
            SyntaxKind.CatchDeclaration);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeSingleVariableDesignation(ctx, descriptor),
            SyntaxKind.SingleVariableDesignation);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeTupleElement(ctx, descriptor),
            SyntaxKind.TupleElement);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeTupleArgument(ctx, descriptor),
            SyntaxKind.Argument);
    }

    private static void AnalyzeNamedType(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        switch (ctx.Node)
        {
            case InterfaceDeclarationSyntax interfaceDeclaration:
                ReportIfInvalid(ctx, descriptor, interfaceDeclaration.Identifier, interfaceDeclaration.Identifier.ValueText, NamingConvention.PascalCase, allowInterfacePrefix: true);
                break;

            case RecordDeclarationSyntax recordDeclaration:
                ReportIfInvalid(ctx, descriptor, recordDeclaration.Identifier, recordDeclaration.Identifier.ValueText, NamingConvention.PascalCase);
                break;

            case BaseTypeDeclarationSyntax typeDeclaration:
                ReportIfInvalid(ctx, descriptor, typeDeclaration.Identifier, typeDeclaration.Identifier.ValueText, NamingConvention.PascalCase);
                break;
        }
    }

    private static void AnalyzeMethod(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        switch (ctx.Node)
        {
            case MethodDeclarationSyntax methodDeclaration:
                ReportIfInvalid(ctx, descriptor, methodDeclaration.Identifier, methodDeclaration.Identifier.ValueText, NamingConvention.PascalCase);
                break;

            case LocalFunctionStatementSyntax localFunction:
                ReportIfInvalid(ctx, descriptor, localFunction.Identifier, localFunction.Identifier.ValueText, NamingConvention.PascalCase);
                break;
        }
    }

    private static void AnalyzeProperty(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var propertyDeclaration = (PropertyDeclarationSyntax)ctx.Node;
        ReportIfInvalid(ctx, descriptor, propertyDeclaration.Identifier, propertyDeclaration.Identifier.ValueText, NamingConvention.PascalCase);
    }

    private static void AnalyzeEvent(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var eventDeclaration = (EventDeclarationSyntax)ctx.Node;
        ReportIfInvalid(ctx, descriptor, eventDeclaration.Identifier, eventDeclaration.Identifier.ValueText, NamingConvention.PascalCase);
    }

    private static void AnalyzeVariableDeclarator(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var variable = (VariableDeclaratorSyntax)ctx.Node;
        var name = variable.Identifier.ValueText;
        if (name == "_")
            return;

        if (variable.Parent is not VariableDeclarationSyntax declaration)
            return;

        switch (declaration.Parent)
        {
            case FieldDeclarationSyntax fieldDeclaration:
                var fieldSymbol = ctx.SemanticModel.GetDeclaredSymbol(variable, ctx.CancellationToken) as IFieldSymbol;
                var fieldConvention = fieldDeclaration.Modifiers.Any(SyntaxKind.ConstKeyword)
                    ? NamingConvention.PascalCase
                    : fieldSymbol?.DeclaredAccessibility == Accessibility.Private
                        ? NamingConvention.PrivateFieldCamelCase
                        : NamingConvention.PascalCase;
                ReportIfInvalid(ctx, descriptor, variable.Identifier, name, fieldConvention);
                return;

            case EventFieldDeclarationSyntax:
                ReportIfInvalid(ctx, descriptor, variable.Identifier, name, NamingConvention.PascalCase);
                return;

            case LocalDeclarationStatementSyntax localDeclaration:
                var localConvention = localDeclaration.Modifiers.Any(SyntaxKind.ConstKeyword)
                    ? NamingConvention.PascalCase
                    : NamingConvention.CamelCase;
                ReportIfInvalid(ctx, descriptor, variable.Identifier, name, localConvention);
                return;

            case ForStatementSyntax:
            case UsingStatementSyntax:
            case FixedStatementSyntax:
                ReportIfInvalid(ctx, descriptor, variable.Identifier, name, NamingConvention.CamelCase);
                return;
        }
    }

    private static void AnalyzeParameter(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var parameter = (ParameterSyntax)ctx.Node;
        var name = parameter.Identifier.ValueText;
        if (string.IsNullOrWhiteSpace(name) || name == "_")
            return;

        if (parameter.Parent is ParameterListSyntax { Parent: RecordDeclarationSyntax })
        {
            ReportIfInvalid(ctx, descriptor, parameter.Identifier, name, NamingConvention.PascalCase);
            return;
        }

        ReportIfInvalid(ctx, descriptor, parameter.Identifier, name, NamingConvention.CamelCase);
    }

    private static void AnalyzeEnumMember(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var enumMember = (EnumMemberDeclarationSyntax)ctx.Node;
        ReportIfInvalid(ctx, descriptor, enumMember.Identifier, enumMember.Identifier.ValueText, NamingConvention.PascalCase);
    }

    private static void AnalyzeNamespace(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        switch (ctx.Node)
        {
            case NamespaceDeclarationSyntax namespaceDeclaration:
                ReportNamespaceSegments(ctx, descriptor, namespaceDeclaration.Name);
                break;

            case FileScopedNamespaceDeclarationSyntax fileScopedNamespaceDeclaration:
                ReportNamespaceSegments(ctx, descriptor, fileScopedNamespaceDeclaration.Name);
                break;
        }
    }

    private static void AnalyzeForEach(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var forEach = (ForEachStatementSyntax)ctx.Node;
        if (forEach.Identifier.ValueText == "_")
            return;

        ReportIfInvalid(ctx, descriptor, forEach.Identifier, forEach.Identifier.ValueText, NamingConvention.CamelCase);
    }

    private static void AnalyzeCatch(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var catchDeclaration = (CatchDeclarationSyntax)ctx.Node;
        if (catchDeclaration.Identifier.IsKind(SyntaxKind.None) || catchDeclaration.Identifier.ValueText == "_")
            return;

        ReportIfInvalid(ctx, descriptor, catchDeclaration.Identifier, catchDeclaration.Identifier.ValueText, NamingConvention.CamelCase);
    }

    private static void AnalyzeSingleVariableDesignation(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var designation = (SingleVariableDesignationSyntax)ctx.Node;
        if (designation.Identifier.ValueText == "_")
            return;

        ReportIfInvalid(ctx, descriptor, designation.Identifier, designation.Identifier.ValueText, NamingConvention.CamelCase);
    }

    private static void AnalyzeTupleElement(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var tupleElement = (TupleElementSyntax)ctx.Node;
        if (tupleElement.Identifier.IsKind(SyntaxKind.None))
            return;

        ReportIfInvalid(ctx, descriptor, tupleElement.Identifier, tupleElement.Identifier.ValueText, NamingConvention.PascalCase);
    }

    private static void AnalyzeTupleArgument(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var argument = (ArgumentSyntax)ctx.Node;
        if (argument.NameColon?.Name is not IdentifierNameSyntax identifierName)
            return;

        if (!argument.Ancestors().OfType<TupleExpressionSyntax>().Any())
            return;

        ReportIfInvalid(ctx, descriptor, identifierName.Identifier, identifierName.Identifier.ValueText, NamingConvention.PascalCase);
    }

    private static void ReportNamespaceSegments(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        NameSyntax namespaceName)
    {
        switch (namespaceName)
        {
            case IdentifierNameSyntax identifierName:
                ReportIfInvalid(ctx, descriptor, identifierName.Identifier, identifierName.Identifier.ValueText, NamingConvention.PascalCase);
                break;

            case QualifiedNameSyntax qualifiedName:
                ReportNamespaceSegments(ctx, descriptor, qualifiedName.Left);
                ReportNamespaceSegments(ctx, descriptor, qualifiedName.Right);
                break;
        }
    }

    private static void ReportIfInvalid(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        SyntaxToken identifier,
        string name,
        NamingConvention convention,
        bool allowInterfacePrefix = false)
    {
        if (IsValid(name, convention, allowInterfacePrefix))
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(descriptor, identifier.GetLocation(), name, convention.DisplayName));
    }

    private static bool IsValid(
        string name,
        NamingConvention convention,
        bool allowInterfacePrefix)
    {
        if (string.IsNullOrWhiteSpace(name))
            return true;

        if (allowInterfacePrefix
            && name.Length > 1
            && name[0] == 'I'
            && char.IsUpper(name[1]))
        {
            return MatchesWordPattern(name.AsSpan(1), startsUpper: true);
        }

        return convention.Kind switch
        {
            NamingConventionKind.PascalCase => MatchesWordPattern(name.AsSpan(), startsUpper: true),
            NamingConventionKind.CamelCase => MatchesWordPattern(name.AsSpan(), startsUpper: false),
            NamingConventionKind.PrivateFieldCamelCase => MatchesPrivateFieldPattern(name.AsSpan()),
            _ => true
        };
    }

    private static bool MatchesPrivateFieldPattern(ReadOnlySpan<char> name)
    {
        if (name.Length < 2 || name[0] != '_')
            return false;

        return MatchesWordPattern(name.Slice(1), startsUpper: false);
    }

    private static bool MatchesWordPattern(ReadOnlySpan<char> name, bool startsUpper)
    {
        if (name.IsEmpty)
            return false;

        if (startsUpper)
        {
            if (!char.IsUpper(name[0]))
                return false;
        }
        else if (!char.IsLower(name[0]))
        {
            return false;
        }

        for (var i = 1; i < name.Length; i++)
        {
            var current = name[i];
            if (char.IsLower(current) || char.IsDigit(current))
                continue;

            if (!char.IsUpper(current))
                return false;

            var previous = name[i - 1];
            if (!char.IsLower(previous) && !char.IsDigit(previous))
                return false;
        }

        return true;
    }

    private enum NamingConventionKind
    {
        PascalCase,
        CamelCase,
        PrivateFieldCamelCase
    }

    private readonly struct NamingConvention(NamingConventionKind kind, string displayName)
    {
        public static readonly NamingConvention PascalCase = new(NamingConventionKind.PascalCase, "PascalCase");
        public static readonly NamingConvention CamelCase = new(NamingConventionKind.CamelCase, "camelCase");
        public static readonly NamingConvention PrivateFieldCamelCase = new(NamingConventionKind.PrivateFieldCamelCase, "_camelCase");

        public NamingConventionKind Kind { get; } = kind;
        public string DisplayName { get; } = displayName;
    }
}
