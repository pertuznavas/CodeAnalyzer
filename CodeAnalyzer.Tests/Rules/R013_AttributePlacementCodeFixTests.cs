using CodeAnalyzer.CodeFixes.Rules;
using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = global::CodeAnalyzer.Tests.Verifiers.CodeFixVerifier<AttributePlacementRule, AttributePlacementCodeFixProvider>;

public class AttributePlacementCodeFixTests
{
    [Fact]
    public async Task Property_attribute_on_same_line_is_moved_above()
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

        var fixedCode = """
            public class ClienteRequest
            {
                [Required]
                public string Nombre { get; set; } = string.Empty;
            }

            public class RequiredAttribute : System.Attribute
            {
            }
            """;

        await Verifier.VerifyCodeFixAsync(code, Expected("Los atributos de la propiedad 'Nombre' deben ir encima de la declaración, no en la misma línea."), fixedCode);
    }

    [Fact]
    public async Task Parameter_attribute_on_previous_line_is_moved_inline()
    {
        var code = """
            public class ClientesController
            {
                public void Crear(
                    [FromBody]
                    string {|#0:nombre|})
                {
                }
            }

            public class FromBodyAttribute : System.Attribute
            {
            }
            """;

        var fixedCode = """
            public class ClientesController
            {
                public void Crear(
                    [FromBody] string nombre)
                {
                }
            }

            public class FromBodyAttribute : System.Attribute
            {
            }
            """;

        await Verifier.VerifyCodeFixAsync(code, Expected("Los atributos del parámetro 'nombre' en 'Crear' deben ir delante del parámetro, en la misma línea."), fixedCode);
    }

    private static DiagnosticResult Expected(string message)
        => Verifier.Diagnostic(RuleIds.R013).WithLocation(0).WithArguments(message);
}
