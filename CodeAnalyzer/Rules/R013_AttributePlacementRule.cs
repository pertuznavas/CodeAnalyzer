using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;
using System.Globalization;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R013 – Ubicación de atributos según el elemento decorado.
/// - En propiedades y campos: el atributo debe ir encima de la declaración.
/// - En parámetros de métodos, constructores y casos equivalentes basados en ParameterSyntax:
///   el atributo debe ir delante del parámetro, en la misma línea del parámetro.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AttributePlacementRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R013;
    public override string Title => "Ubicación incorrecta de atributos";
    public override string MessageFormat => "{0}";
    public override string Description => "Los atributos de propiedades y campos deben ir encima de la declaración. Los atributos de parámetros deben ir delante del parámetro, en la misma línea del parámetro.";
    public override string Category => "Convención";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        // Se analiza la declaración (y no la lista de atributos) para que el diagnóstico,
        // ubicado en el nombre del miembro, quede dentro del nodo analizado.
        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeDeclaration(ctx, descriptor),
            Microsoft.CodeAnalysis.CSharp.SyntaxKind.PropertyDeclaration,
            Microsoft.CodeAnalysis.CSharp.SyntaxKind.FieldDeclaration,
            Microsoft.CodeAnalysis.CSharp.SyntaxKind.Parameter);
    }

    private static void AnalyzeDeclaration(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        switch (ctx.Node)
        {
            case PropertyDeclarationSyntax propertyDeclaration:
                foreach (var attributeList in propertyDeclaration.AttributeLists)
                {
                    AnalyzeMemberAttributeList(
                        ctx,
                        descriptor,
                        attributeList,
                        propertyDeclaration.Identifier.GetLocation(),
                        "propiedad",
                        propertyDeclaration.Identifier.ValueText);
                }

                break;

            case FieldDeclarationSyntax fieldDeclaration:
                foreach (var attributeList in fieldDeclaration.AttributeLists)
                    AnalyzeFieldAttributeList(ctx, descriptor, attributeList, fieldDeclaration);

                break;

            case ParameterSyntax parameter:
                foreach (var attributeList in parameter.AttributeLists)
                    AnalyzeParameterAttributeList(ctx, descriptor, attributeList, parameter);

                break;
        }
    }

    private static void AnalyzeMemberAttributeList(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        AttributeListSyntax attributeList,
        Location memberLocation,
        string memberType,
        string memberName)
    {
        var attributeLine = attributeList.GetLocation().GetLineSpan().EndLinePosition.Line;
        var memberLine = memberLocation.GetLineSpan().StartLinePosition.Line;

        if (attributeLine < memberLine)
            return;

        ctx.ReportDiagnostic(CreateAttributeDiagnostic(
            descriptor,
            memberLocation,
            attributeList,
            string.Format(
                "Los atributos de la {0} '{1}' deben ir encima de la declaración, no en la misma línea.",
                memberType,
                memberName)));
    }

    private static void AnalyzeFieldAttributeList(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        AttributeListSyntax attributeList,
        FieldDeclarationSyntax fieldDeclaration)
    {
        var firstVariable = fieldDeclaration.Declaration != null
            && fieldDeclaration.Declaration.Variables.Count > 0
            ? fieldDeclaration.Declaration.Variables[0]
            : null;

        if (firstVariable is null)
            return;

        var attributeLine = attributeList.GetLocation().GetLineSpan().EndLinePosition.Line;
        var fieldLine = firstVariable.Identifier.GetLocation().GetLineSpan().StartLinePosition.Line;

        if (attributeLine < fieldLine)
            return;

        ctx.ReportDiagnostic(CreateAttributeDiagnostic(
            descriptor,
            firstVariable.Identifier.GetLocation(),
            attributeList,
            string.Format(
                "Los atributos del campo '{0}' deben ir encima de la declaración, no en la misma línea.",
                firstVariable.Identifier.ValueText)));
    }

    private static void AnalyzeParameterAttributeList(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        AttributeListSyntax attributeList,
        ParameterSyntax parameter)
    {
        if (parameter.Identifier.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.None))
            return;

        var attributeLine = attributeList.GetLocation().GetLineSpan().StartLinePosition.Line;
        var parameterLine = parameter.Identifier.GetLocation().GetLineSpan().StartLinePosition.Line;

        if (attributeLine == parameterLine)
            return;

        var containerName = GetParameterContainerName(parameter);
        var parameterName = parameter.Identifier.ValueText;

        ctx.ReportDiagnostic(CreateAttributeDiagnostic(
            descriptor,
            parameter.Identifier.GetLocation(),
            attributeList,
            string.Format(
                "Los atributos del parámetro '{0}' en '{1}' deben ir delante del parámetro, en la misma línea.",
                parameterName,
                containerName)));
    }

    /// <summary>Propiedad del diagnóstico con la posición de la lista de atributos a reubicar.</summary>
    public const string AttributeListSpanStartProperty = "AttributeListSpanStart";

    /// <summary>
    /// Reporta sobre el nombre del miembro y guarda la posición de la lista de atributos
    /// en las propiedades del diagnóstico, que es la que usa el code fix para reubicarla.
    /// </summary>
    private static Diagnostic CreateAttributeDiagnostic(
        DiagnosticDescriptor descriptor,
        Location memberLocation,
        AttributeListSyntax attributeList,
        string message)
    {
        var properties = ImmutableDictionary<string, string?>.Empty
            .Add(AttributeListSpanStartProperty, attributeList.SpanStart.ToString(CultureInfo.InvariantCulture));

        return Diagnostic.Create(descriptor, memberLocation, properties, message);
    }

    private static string GetParameterContainerName(ParameterSyntax parameter)
    {
        var parent = parameter.Parent;
        if (parent is null || parent.Parent is null)
            return "el miembro";

        var container = parent.Parent;

        var method = container as MethodDeclarationSyntax;
        if (method is not null)
            return method.Identifier.ValueText;

        var constructor = container as ConstructorDeclarationSyntax;
        if (constructor is not null)
            return constructor.Identifier.ValueText;

        var localFunction = container as LocalFunctionStatementSyntax;
        if (localFunction is not null)
            return localFunction.Identifier.ValueText;

        var recordDeclaration = container as RecordDeclarationSyntax;
        if (recordDeclaration is not null)
            return recordDeclaration.Identifier.ValueText;

        return "el miembro";
    }
}