using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R029 – La autorización debe usar [Auth] y constantes centralizadas de EntitiesPermissions.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AuthAttributeMustUseCentralizedPermissionsRule : BaseAnalyzerRule
{
    private const string RequiredPermissionsTypeMetadataName = "Backend.Config.Entities.Permissions";
    private const string ReplaceAuthorizeMessage = "Use [Auth] en lugar de [Authorize] en la clase o acción.";
    private const string MissingAuthMessage = "El endpoint '{0}' debe declarar [Auth] en la acción o en la clase controladora.";
    private const string CentralizedPermissionsMessage =
        "El atributo [Auth] debe usar constantes de 'Backend.Config.Entities.Permissions' en lugar de strings directos o constantes externas.";
    private static readonly HashSet<string> EndpointAttributeNames = new(StringComparer.Ordinal)
    {
        "HttpGet",
        "HttpGetAttribute",
        "HttpPost",
        "HttpPostAttribute",
        "HttpPut",
        "HttpPutAttribute",
        "HttpDelete",
        "HttpDeleteAttribute",
        "HttpPatch",
        "HttpPatchAttribute",
        "AcceptVerbs",
        "AcceptVerbsAttribute",
    };

    public override string RuleId => RuleIds.R029;
    public override string Title => "La autorización debe usar [Auth] y permisos centralizados";
    public override string MessageFormat => "{0}";
    public override string Description =>
        "Se prohíbe [Authorize] y se exige [Auth] a nivel de clase o acción. " +
        "Además, [Auth] debe recibir constantes de Backend.Config.Entities.Permissions " +
        "en lugar de strings literales o constantes declaradas en otros tipos.";
    public override string Category => "Skill";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);
        var entitiesPermissionsType = context.Compilation.GetTypeByMetadataName(RequiredPermissionsTypeMetadataName);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeAttribute(ctx, descriptor, entitiesPermissionsType),
            SyntaxKind.Attribute);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeEndpointMethod(ctx, descriptor),
            SyntaxKind.MethodDeclaration);
    }

    private static void AnalyzeAttribute(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        INamedTypeSymbol? entitiesPermissionsType)
    {
        var attribute = (AttributeSyntax)ctx.Node;
        if (!IsClassOrMethodAttribute(attribute))
            return;

        var attributeType = GetAttributeTypeSymbol(attribute, ctx.SemanticModel, ctx.CancellationToken);
        if (attributeType is null)
            return;

        if (IsAttributeType(attributeType, "AuthorizeAttribute"))
        {
            ctx.ReportDiagnostic(CreateDiagnostic(
                descriptor,
                attribute.Name.GetLocation(),
                ReplaceAuthorizeMessage));
            return;
        }

        if (!IsAttributeType(attributeType, "AuthAttribute"))
            return;
        foreach (var argument in (attribute.ArgumentList?.Arguments ?? default).Where(argument => !IsValidPermissionExpression(argument.Expression, ctx.SemanticModel, ctx.CancellationToken, entitiesPermissionsType)))
        {
            ctx.ReportDiagnostic(CreateDiagnostic(
                            descriptor,
                            argument.Expression.GetLocation(),
                            CentralizedPermissionsMessage));
        }
    }

    private static void AnalyzeEndpointMethod(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var method = (MethodDeclarationSyntax)ctx.Node;
        if (!IsEndpointMethod(method, ctx.SemanticModel))
            return;

        if (HasAuthOrAuthorizeOnMethodOrController(method, ctx.SemanticModel, ctx.CancellationToken))
            return;

        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            method.Identifier.GetLocation(),
            string.Format(MissingAuthMessage, method.Identifier.ValueText)));
    }

    private static bool IsClassOrMethodAttribute(AttributeSyntax attribute)
        => attribute.Parent?.Parent is ClassDeclarationSyntax or MethodDeclarationSyntax;

    private static bool IsEndpointMethod(MethodDeclarationSyntax method, SemanticModel semanticModel)
    {
        if (!method.Modifiers.Any(SyntaxKind.PublicKeyword))
            return false;

        if (method.Parent is not ClassDeclarationSyntax classDeclaration)
            return false;

        if (!IsController(classDeclaration, semanticModel))
            return false;

        return method.AttributeLists
            .SelectMany(list => list.Attributes)
            .Any(IsEndpointAttributeSyntax);
    }

    private static bool IsController(ClassDeclarationSyntax classDeclaration, SemanticModel semanticModel)
    {
        if (classDeclaration.Identifier.ValueText.EndsWith("Controller", StringComparison.Ordinal))
            return true;

        var symbol = semanticModel.GetDeclaredSymbol(classDeclaration);
        for (var current = symbol; current is not null; current = current.BaseType)
        {
            if (current.Name is "ControllerBase" or "Controller")
                return true;
        }

        return false;
    }

    private static bool IsEndpointAttributeSyntax(AttributeSyntax attribute) =>
        EndpointAttributeNames.Contains(GetSimpleAttributeName(attribute.Name));

    private static bool HasAuthOrAuthorizeOnMethodOrController(
        MethodDeclarationSyntax method,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (HasAuthOrAuthorizeAttribute(method.AttributeLists, semanticModel, cancellationToken))
            return true;

        return method.Parent is ClassDeclarationSyntax classDeclaration
            && HasAuthOrAuthorizeAttribute(classDeclaration.AttributeLists, semanticModel, cancellationToken);
    }

    private static bool HasAuthOrAuthorizeAttribute(
        SyntaxList<AttributeListSyntax> attributeLists,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        foreach (var attribute in attributeLists.SelectMany(list => list.Attributes))
        {
            var attributeType = GetAttributeTypeSymbol(attribute, semanticModel, cancellationToken);
            if (attributeType is null)
                continue;

            if (IsAttributeType(attributeType, "AuthAttribute")
                || IsAttributeType(attributeType, "AuthorizeAttribute"))
            {
                return true;
            }
        }

        return false;
    }

    private static INamedTypeSymbol? GetAttributeTypeSymbol(
        AttributeSyntax attribute,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var symbol = semanticModel.GetSymbolInfo(attribute, cancellationToken).Symbol as IMethodSymbol;
        if (symbol?.ContainingType is not null)
            return symbol.ContainingType;

        return semanticModel.GetTypeInfo(attribute, cancellationToken).Type as INamedTypeSymbol;
    }

    private static bool IsAttributeType(INamedTypeSymbol attributeType, string metadataName)
        => string.Equals(attributeType.Name, metadataName, StringComparison.Ordinal)
        || string.Equals(attributeType.ToDisplayString(), metadataName, StringComparison.Ordinal);

    private static string GetSimpleAttributeName(NameSyntax nameSyntax) =>
        nameSyntax switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
            AliasQualifiedNameSyntax aliasQualified => aliasQualified.Name.Identifier.ValueText,
            _ => string.Empty
        };

    private static bool IsValidPermissionExpression(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        INamedTypeSymbol? entitiesPermissionsType)
    {
        expression = Unwrap(expression);

        if (expression is ArrayCreationExpressionSyntax arrayCreation)
            return arrayCreation.Initializer is null
                || arrayCreation.Initializer.Expressions.All(item =>
                    IsValidPermissionExpression(item, semanticModel, cancellationToken, entitiesPermissionsType));

        if (expression is ImplicitArrayCreationExpressionSyntax implicitArrayCreation)
        {
            return implicitArrayCreation.Initializer.Expressions.All(item =>
                IsValidPermissionExpression(item, semanticModel, cancellationToken, entitiesPermissionsType));
        }

        if (expression is CollectionExpressionSyntax collectionExpression)
        {
            return collectionExpression.Elements
                .OfType<ExpressionElementSyntax>()
                .Select(element => element.Expression)
                .All(item => IsValidPermissionExpression(item, semanticModel, cancellationToken, entitiesPermissionsType));
        }

        var referencedSymbol = semanticModel.GetSymbolInfo(expression, cancellationToken).Symbol;
        if (IsEntitiesPermissionsMember(referencedSymbol, entitiesPermissionsType))
            return true;

        var constantValue = semanticModel.GetConstantValue(expression, cancellationToken);
        if (constantValue.HasValue && constantValue.Value is string)
            return false;

        return referencedSymbol is null;
    }

    private static ExpressionSyntax Unwrap(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
            expression = parenthesized.Expression;

        return expression;
    }

    private static bool IsEntitiesPermissionsMember(
        ISymbol? symbol,
        INamedTypeSymbol? entitiesPermissionsType)
    {
        var containingType = symbol switch
        {
            IFieldSymbol field => field.ContainingType,
            IPropertySymbol property => property.ContainingType,
            _ => null
        };

        if (containingType is null)
            return false;

        if (entitiesPermissionsType is not null
            && SymbolEqualityComparer.Default.Equals(containingType, entitiesPermissionsType))
        {
            return true;
        }

        return containingType.Name == "Permissions"
            && containingType.ContainingNamespace.ToDisplayString() == "Backend.Config.Entities";
    }
}
