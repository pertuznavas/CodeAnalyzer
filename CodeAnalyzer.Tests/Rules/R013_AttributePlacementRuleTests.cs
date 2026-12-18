using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = CSharpAnalyzerVerifier<AttributePlacementRule, DefaultVerifier>;

public class AttributePlacementRuleTests
{
    [Fact]
    public async Task Property_attribute_above_property_is_clean()
    {
        var code = """
            public class ClienteRequest
            {
                [Required]
                public string Nombre { get; set; } = string.Empty;
            }

            public class RequiredAttribute : System.Attribute
            {
            }
            """;

        var test = new CSharpAnalyzerTest<AttributePlacementRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Property_attribute_on_same_line_reports()
    {
        var code = """
            public class ClienteRequest
            {
                [Required] public string {|#0:Nombre|} { get; set; } = string.Empty;
            }

            public class RequiredAttribute : System.Attribute
            {
            }
            """;

        var test = new CSharpAnalyzerTest<AttributePlacementRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R013)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Los atributos de la propiedad 'Nombre' deben ir encima de la declaración, no en la misma línea."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Field_attribute_above_field_is_clean()
    {
        var code = """
            public class ClienteService
            {
                [JsonIgnore]
                private readonly string _name = string.Empty;
            }

            public class JsonIgnoreAttribute : System.Attribute
            {
            }
            """;

        var test = new CSharpAnalyzerTest<AttributePlacementRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Field_attribute_on_same_line_reports()
    {
        var code = """
            public class ClienteService
            {
                [JsonIgnore] private readonly string {|#0:_name|} = string.Empty;
            }

            public class JsonIgnoreAttribute : System.Attribute
            {
            }
            """;

        var test = new CSharpAnalyzerTest<AttributePlacementRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R013)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Los atributos del campo '_name' deben ir encima de la declaración, no en la misma línea."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Method_parameter_attribute_inline_is_clean()
    {
        var code = """
            public class ClienteController
            {
                public void Crear([FromBody] ClienteRequest request)
                {
                }
            }

            public class ClienteRequest
            {
            }

            public class FromBodyAttribute : System.Attribute
            {
            }
            """;

        var test = new CSharpAnalyzerTest<AttributePlacementRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Method_parameter_attribute_on_previous_line_reports()
    {
        var code = """
            public class ClienteController
            {
                public void Crear(
                    [FromBody]
                    ClienteRequest {|#0:request|})
                {
                }
            }

            public class ClienteRequest
            {
            }

            public class FromBodyAttribute : System.Attribute
            {
            }
            """;

        var test = new CSharpAnalyzerTest<AttributePlacementRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R013)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Los atributos del parámetro 'request' en 'Crear' deben ir delante del parámetro, en la misma línea."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Constructor_parameter_attribute_inline_is_clean()
    {
        var code = """
            public class ClienteService
            {
                public ClienteService([FromServices] IRepository repository)
                {
                }
            }

            public interface IRepository
            {
            }

            public class FromServicesAttribute : System.Attribute
            {
            }
            """;

        var test = new CSharpAnalyzerTest<AttributePlacementRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Constructor_parameter_attribute_on_previous_line_reports()
    {
        var code = """
            public class ClienteService
            {
                public ClienteService(
                    [FromServices]
                    IRepository {|#0:repository|})
                {
                }
            }

            public interface IRepository
            {
            }

            public class FromServicesAttribute : System.Attribute
            {
            }
            """;

        var test = new CSharpAnalyzerTest<AttributePlacementRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R013)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Los atributos del parámetro 'repository' en 'ClienteService' deben ir delante del parámetro, en la misma línea."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Record_primary_constructor_parameter_attribute_inline_is_clean()
    {
        var code = """
            public record ClienteRecord([FromBody] string Nombre);

            public class FromBodyAttribute : System.Attribute
            {
            }
            """;

        var test = new CSharpAnalyzerTest<AttributePlacementRule, DefaultVerifier>
        {
            TestCode = code,
            ReferenceAssemblies = ReferenceAssemblies.Net.Net90,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Record_primary_constructor_parameter_attribute_on_previous_line_reports()
    {
        var code = """
            public record ClienteRecord(
                [FromBody]
                string {|#0:Nombre|});

            public class FromBodyAttribute : System.Attribute
            {
            }
            """;

        var test = new CSharpAnalyzerTest<AttributePlacementRule, DefaultVerifier>
        {
            TestCode = code,
            ReferenceAssemblies = ReferenceAssemblies.Net.Net90,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R013)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Los atributos del parámetro 'Nombre' en 'ClienteRecord' deben ir delante del parámetro, en la misma línea."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Multiple_property_attributes_above_property_are_clean()
    {
        var code = """
            public class ClienteRequest
            {
                [Required]
                [MaxLength(10)]
                public string Nombre { get; set; } = string.Empty;
            }

            public class RequiredAttribute : System.Attribute
            {
            }

            public class MaxLengthAttribute : System.Attribute
            {
                public MaxLengthAttribute(int value)
                {
                }
            }
            """;

        var test = new CSharpAnalyzerTest<AttributePlacementRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }
}