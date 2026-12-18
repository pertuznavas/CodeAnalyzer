using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = CSharpAnalyzerVerifier<Iso8601AttributeOnRequestDtoRule, DefaultVerifier>;

public class Iso8601AttributeOnRequestDtoRuleTests
{
    // ── Helper ─────────────────────────────────────────────────────────────────

    private static Task VerifyWithPath(string code, string filePath, params DiagnosticResult[] expected)
    {
        var test = new CSharpAnalyzerTest<Iso8601AttributeOnRequestDtoRule, DefaultVerifier>();
        test.TestState.Sources.Add((filePath, code));
        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }

    // ── Stub del atributo (necesario para que compile el código de test) ───────

    private const string AttributeStub = """
        namespace MyProject.Attributes {
            [System.AttributeUsage(System.AttributeTargets.Property)]
            public class Iso8601UtcDateTimeAttribute : System.Attribute { }
        }
        """;

    // ── Casos que deben reportar ───────────────────────────────────────────────

    [Fact]
    public async Task DateTimeOffset_in_Request_without_attribute_reports()
    {
        var code = """
            using System;
            class CreateOrderRequest {
                public string Name { get; set; }
                public DateTimeOffset {|#0:DeliveryDate|} { get; set; }
            }
            """;

        var expected = Verifier.Diagnostic(RuleIds.R005)
            .WithLocation(0).WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("La propiedad 'DeliveryDate' en el DTO de Request 'CreateOrderRequest' es de tipo fecha y debe tener el atributo [Iso8601UtcDateTime].");

        await VerifyWithPath(code,
            @"C:\repo\Modules\Pedidos\DTOs\Requests\CreateOrderRequest.cs",
            expected);
    }

    [Fact]
    public async Task Nullable_DateTimeOffset_in_Request_without_attribute_reports()
    {
        var code = """
            using System;
            class CreateOrderRequest {
                public DateTimeOffset? {|#0:DeliveryDate|} { get; set; }
            }
            """;

        var expected = Verifier.Diagnostic(RuleIds.R005)
            .WithLocation(0).WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("La propiedad 'DeliveryDate' en el DTO de Request 'CreateOrderRequest' es de tipo fecha y debe tener el atributo [Iso8601UtcDateTime].");

        await VerifyWithPath(code,
            @"C:\repo\Modules\Pedidos\DTOs\Requests\CreateOrderRequest.cs",
            expected);
    }

    [Fact]
    public async Task DateTime_in_Request_without_attribute_reports()
    {
        var code = """
            using System;
            class CreateOrderRequest {
                public DateTime {|#0:DeliveryDate|} { get; set; }
            }
            """;

        var expected = Verifier.Diagnostic(RuleIds.R005)
            .WithLocation(0).WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("La propiedad 'DeliveryDate' en el DTO de Request 'CreateOrderRequest' es de tipo fecha y debe tener el atributo [Iso8601UtcDateTime].");

        await VerifyWithPath(code,
            @"C:\repo\Modules\Pedidos\DTOs\Requests\CreateOrderRequest.cs",
            expected);
    }

    [Fact]
    public async Task DateTimeOffset_in_shared_Dto_without_attribute_reports()
    {
        // DTO en raíz de DTOs (compartido Request+Response) también aplica
        var code = """
            using System;
            class DateRangeDto {
                public DateTimeOffset {|#0:From|} { get; set; }
                public DateTimeOffset {|#1:To|}   { get; set; }
            }
            """;

        await VerifyWithPath(code,
            @"C:\repo\Modules\Reportes\DTOs\DateRangeDto.cs",
            Verifier.Diagnostic(RuleIds.R005).WithLocation(0).WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("La propiedad 'From' en el DTO de Request 'DateRangeDto' es de tipo fecha y debe tener el atributo [Iso8601UtcDateTime]."),
            Verifier.Diagnostic(RuleIds.R005).WithLocation(1).WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("La propiedad 'To' en el DTO de Request 'DateRangeDto' es de tipo fecha y debe tener el atributo [Iso8601UtcDateTime]."));
    }

    [Fact]
    public async Task DateTimeOffset_in_Request_subdirectory_without_attribute_reports()
    {
        var code = """
            using System;
            class FilterRequest {
                public DateTimeOffset {|#0:StartDate|} { get; set; }
            }
            """;

        var expected = Verifier.Diagnostic(RuleIds.R005)
            .WithLocation(0).WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("La propiedad 'StartDate' en el DTO de Request 'FilterRequest' es de tipo fecha y debe tener el atributo [Iso8601UtcDateTime].");

        await VerifyWithPath(code,
            @"C:\repo\Modules\Reportes\DTOs\Queries\Requests\FilterRequest.cs",
            expected);
    }

    [Fact]
    public async Task DateTimeOffset_in_Dtos_Request_without_attribute_reports()
    {
        var code = """
            using System;
            class CreateOrderRequest {
                public DateTimeOffset {|#0:DeliveryDate|} { get; set; }
            }
            """;

        var expected = Verifier.Diagnostic(RuleIds.R005)
            .WithLocation(0).WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("La propiedad 'DeliveryDate' en el DTO de Request 'CreateOrderRequest' es de tipo fecha y debe tener el atributo [Iso8601UtcDateTime].");

        await VerifyWithPath(code,
            @"C:\repo\Modules\Pedidos\Dtos\Requests\CreateOrderRequest.cs",
            expected);
    }

    // ── Casos que NO deben reportar ────────────────────────────────────────────

    [Fact]
    public async Task DateTimeOffset_with_attribute_is_clean()
    {
        var code = """
            using System;
            using MyProject.Attributes;
            class CreateOrderRequest {
                [Iso8601UtcDateTime]
                public DateTimeOffset DeliveryDate { get; set; }
            }
            """ + AttributeStub;

        await VerifyWithPath(code,
            @"C:\repo\Modules\Pedidos\DTOs\Requests\CreateOrderRequest.cs");
    }

    [Fact]
    public async Task DateTimeOffset_in_Response_without_attribute_is_clean()
    {
        // En Response no se exige el atributo
        var code = """
            using System;
            class OrderDetailResponse {
                public DateTimeOffset DeliveryDate { get; set; }
            }
            """;

        await VerifyWithPath(code,
            @"C:\repo\Modules\Pedidos\DTOs\Responses\OrderDetailResponse.cs");
    }

    [Fact]
    public async Task Iso8601_attribute_in_Response_reports_invalid_usage()
    {
        var code = """
            using System;
            using MyProject.Attributes;
            class OrderDetailResponse {
                [Iso8601UtcDateTime]
                public DateTimeOffset {|#0:DeliveryDate|} { get; set; }
            }
            """ + AttributeStub;

        var expected = Verifier.Diagnostic(RuleIds.R005)
            .WithLocation(0).WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("La propiedad 'DeliveryDate' en 'OrderDetailResponse' usa [Iso8601UtcDateTime], pero este atributo solo está permitido en Request DTOs o DTOs compartidos de entrada/salida.");

        await VerifyWithPath(code,
            @"C:\repo\Modules\Pedidos\DTOs\Responses\OrderDetailResponse.cs",
            expected);
    }

    [Fact]
    public async Task Iso8601_attribute_outside_dto_reports_invalid_usage()
    {
        var code = """
            using System;
            using MyProject.Attributes;
            class SomeService {
                [Iso8601UtcDateTime]
                public DateTimeOffset {|#0:LastRun|} { get; set; }
            }
            """ + AttributeStub;

        var expected = Verifier.Diagnostic(RuleIds.R005)
            .WithLocation(0).WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("La propiedad 'LastRun' en 'SomeService' usa [Iso8601UtcDateTime], pero este atributo solo está permitido en Request DTOs o DTOs compartidos de entrada/salida.");

        await VerifyWithPath(code, @"C:\repo\Services\SomeService.cs", expected);
    }

    [Fact]
    public async Task Non_date_property_in_Request_is_clean()
    {
        var code = """
            using System;
            class CreateOrderRequest {
                public string  Name     { get; set; }
                public int     Quantity { get; set; }
                public decimal Price    { get; set; }
            }
            """;

        await VerifyWithPath(code,  
            @"C:\repo\Modules\Pedidos\DTOs\Requests\CreateOrderRequest.cs");
    }

    [Fact]
    public async Task DateTimeOffset_outside_Modulos_is_clean()
    {
        var code = """
            using System;
            class SomeService {
                public DateTimeOffset LastRun { get; set; }
            }
            """;

        await VerifyWithPath(code, @"C:\repo\Services\SomeService.cs");
    }

    [Fact]
    public async Task Nullable_DateTimeOffset_with_attribute_is_clean()
    {
        var code = """
            using System;
            using MyProject.Attributes;
            class FilterRequest {
                [Iso8601UtcDateTime]
                public DateTimeOffset? StartDate { get; set; }
            }
            """ + AttributeStub;

        await VerifyWithPath(code,
            @"C:\repo\Modules\Reportes\DTOs\Requests\FilterRequest.cs");
    }
}
