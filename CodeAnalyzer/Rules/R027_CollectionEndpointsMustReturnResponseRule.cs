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
/// R027 – Todo endpoint que devuelva una colección debe responder con Response&lt;TData&gt;.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CollectionEndpointsMustReturnResponseRule : BaseAnalyzerRule
{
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

    private static readonly HashSet<string> ResultWrapperMethodNames = new(StringComparer.Ordinal)
    {
        "Ok",
        "Created",
        "CreatedAtAction",
        "CreatedAtRoute",
        "Accepted",
        "AcceptedAtAction",
        "AcceptedAtRoute",
        "Json",
    };

    public override string RuleId => RuleIds.R027;
    public override string Title => "Los endpoints que devuelven colecciones deben usar Response<TData>";
    public override string MessageFormat => "El endpoint '{0}' devuelve una colección y debe responder con 'Response<TData>'.";
    public override string Description =>
        "Los endpoints HTTP que devuelven colecciones no deben exponer listas o enumerables directamente. " +
        "Deben responder con Response<TData> para estandarizar la forma del contrato.";
    public override string Category => "Arquitectura";

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        var descriptor = GetDescriptor(settings);

        RegisterSyntaxNodeAction(
            context,
            settings,
            ctx => AnalyzeMethod(ctx, descriptor),
            SyntaxKind.MethodDeclaration);
    }

    private static void AnalyzeMethod(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor)
    {
        var method = (MethodDeclarationSyntax)ctx.Node;
        if (!IsEndpointMethod(method, ctx.SemanticModel))
            return;

        var returnType = ctx.SemanticModel.GetTypeInfo(method.ReturnType, ctx.CancellationToken).Type;
        if (ReturnsCollectionWithoutResponseWrapper(returnType))
        {
            Report(ctx, descriptor, method);
            return;
        }

        if (!IsOpaqueEndpointReturnType(returnType))
            return;

        if (BodyReturnsCollectionWithoutResponse(ctx, method))
            Report(ctx, descriptor, method);
    }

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
            .Any(IsEndpointAttribute);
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

    private static bool IsEndpointAttribute(AttributeSyntax attribute)
    {
        var name = attribute.Name switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
            AliasQualifiedNameSyntax aliasQualified => aliasQualified.Name.Identifier.ValueText,
            _ => string.Empty
        };

        return EndpointAttributeNames.Contains(name);
    }

    private static bool ReturnsCollectionWithoutResponseWrapper(ITypeSymbol? returnType)
    {
        var payloadType = UnwrapReturnType(returnType);
        return payloadType is not null
            && !IsResponseWrapper(payloadType)
            && IsCollectionType(payloadType);
    }

    private static ITypeSymbol? UnwrapReturnType(ITypeSymbol? type)
    {
        var current = type;

        while (current is INamedTypeSymbol namedType)
        {
            if (IsResponseWrapper(namedType))
                return namedType;

            if (IsKnownAsyncWrapper(namedType) || IsGenericActionResult(namedType))
            {
                current = namedType.TypeArguments[0];
                continue;
            }

            break;
        }

        return current;
    }

    private static bool IsOpaqueEndpointReturnType(ITypeSymbol? returnType)
    {
        var payloadType = UnwrapOpaqueReturnType(returnType);
        return payloadType is not null && IsOpaqueResultType(payloadType);
    }

    private static ITypeSymbol? UnwrapOpaqueReturnType(ITypeSymbol? type)
    {
        var current = type;

        while (current is INamedTypeSymbol namedType && IsKnownAsyncWrapper(namedType))
        {
            current = namedType.TypeArguments[0];
        }

        return current;
    }

    private static bool BodyReturnsCollectionWithoutResponse(
        SyntaxNodeAnalysisContext ctx,
        MethodDeclarationSyntax method)
    {
        foreach (var expression in EnumerateReturnedExpressions(method))
        {
            var payload = ExtractPayloadExpression(expression);
            if (payload is null)
                continue;

            var payloadType = ctx.SemanticModel.GetTypeInfo(payload, ctx.CancellationToken).Type;
            if (payloadType is null)
                continue;

            var unwrappedPayloadType = UnwrapReturnType(payloadType);
            if (unwrappedPayloadType is null || IsResponseWrapper(unwrappedPayloadType))
                continue;

            if (IsCollectionType(unwrappedPayloadType))
                return true;
        }

        return false;
    }

    private static IEnumerable<ExpressionSyntax> EnumerateReturnedExpressions(MethodDeclarationSyntax method)
    {
        if (method.ExpressionBody is not null)
            yield return method.ExpressionBody.Expression;

        if (method.Body is null)
            yield break;

        foreach (var returnStatement in method.Body.DescendantNodes().OfType<ReturnStatementSyntax>())
        {
            if (returnStatement.Expression is not null)
                yield return returnStatement.Expression;
        }
    }

    private static ExpressionSyntax? ExtractPayloadExpression(ExpressionSyntax expression)
    {
        return expression switch
        {
            AwaitExpressionSyntax awaitExpression => ExtractPayloadExpression(awaitExpression.Expression),
            InvocationExpressionSyntax invocation when TryGetPayloadFromResultWrapper(invocation, out var payload) => payload,
            _ => expression
        };
    }

    private static bool TryGetPayloadFromResultWrapper(
        InvocationExpressionSyntax invocation,
        out ExpressionSyntax? payload)
    {
        payload = null;

        var methodName = invocation.Expression switch
        {
            MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            _ => string.Empty
        };

        if (string.IsNullOrEmpty(methodName))
            return false;

        if (!ResultWrapperMethodNames.Contains(methodName))
            return false;

        var arguments = invocation.ArgumentList.Arguments;
        if (arguments.Count == 0)
            return false;

        payload = arguments[arguments.Count - 1].Expression;
        return true;
    }

    private static bool IsResponseWrapper(ITypeSymbol type) =>
        type is INamedTypeSymbol namedType
        && namedType.Name == "Response"
        && namedType.TypeArguments.Length == 1;

    private static bool IsKnownAsyncWrapper(INamedTypeSymbol type) =>
        type.TypeArguments.Length == 1
        && type.Name is "Task" or "ValueTask"
        && type.ContainingNamespace.ToDisplayString() == "System.Threading.Tasks";

    private static bool IsGenericActionResult(INamedTypeSymbol type) =>
        type.TypeArguments.Length == 1
        && type.Name == "ActionResult"
        && type.ContainingNamespace.ToDisplayString() == "Microsoft.AspNetCore.Mvc";

    private static bool IsOpaqueResultType(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol namedType
            && namedType.Name == "ActionResult"
            && namedType.TypeArguments.Length == 0
            && namedType.ContainingNamespace.ToDisplayString() == "Microsoft.AspNetCore.Mvc")
        {
            return true;
        }

        return type.Name is "IActionResult" or "IResult";
    }

    private static bool IsCollectionType(ITypeSymbol type)
    {
        if (type.SpecialType == SpecialType.System_String)
            return false;

        if (type is IArrayTypeSymbol arrayType)
            return arrayType.ElementType.SpecialType != SpecialType.System_Byte;

        if (type is INamedTypeSymbol namedType
            && namedType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
        {
            return IsCollectionType(namedType.TypeArguments[0]);
        }

        return type.AllInterfaces.Any(IsEnumerableInterface);
    }

    private static bool IsEnumerableInterface(INamedTypeSymbol interfaceType)
    {
        if (interfaceType.SpecialType == SpecialType.System_Collections_IEnumerable)
            return true;

        return interfaceType.Name == "IEnumerable"
            && interfaceType.TypeArguments.Length == 1
            && interfaceType.ContainingNamespace.ToDisplayString() == "System.Collections.Generic";
    }

    private static void Report(
        SyntaxNodeAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        MethodDeclarationSyntax method)
    {
        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            method.Identifier.GetLocation(),
            method.Identifier.ValueText));
    }
}
