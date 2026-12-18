using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = CSharpAnalyzerVerifier<NoBlankLinesBetweenNamespaceAndClassBracesRule, DefaultVerifier>;

public class NoBlankLinesBetweenNamespaceAndClassBracesRuleTests
{
    [Fact]
    public async Task Block_scoped_namespace_without_blank_lines_is_clean()
    {
        var code = """
            namespace Application.Services
            {
                public class ClienteService
                {
                }
            }
            """;

        var test = new CSharpAnalyzerTest<NoBlankLinesBetweenNamespaceAndClassBracesRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Block_scoped_namespace_with_blank_line_after_open_brace_reports()
    {
        var code = """
            namespace Application.Services
            {

                public class {|#0:ClienteService|}
                {
                }
            }
            """;

        var test = new CSharpAnalyzerTest<NoBlankLinesBetweenNamespaceAndClassBracesRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R017)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("No debe haber líneas en blanco entre la llave de apertura del namespace y la primera clase, incluso si hay comentarios o documentación."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Block_scoped_namespace_with_comment_immediately_after_open_brace_is_clean()
    {
        var code = """
            namespace Application.Services
            {
                // Comentario
                public class ClienteService
                {
                }
            }
            """;

        var test = new CSharpAnalyzerTest<NoBlankLinesBetweenNamespaceAndClassBracesRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Block_scoped_namespace_with_documentation_immediately_after_open_brace_is_clean()
    {
        var code = """
            namespace Application.Services
            {
                /// <summary>
                /// Servicio.
                /// </summary>
                public class ClienteService
                {
                }
            }
            """;

        var test = new CSharpAnalyzerTest<NoBlankLinesBetweenNamespaceAndClassBracesRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Block_scoped_namespace_with_blank_line_before_comment_after_open_brace_reports()
    {
        var code = """
            namespace Application.Services
            {

                // Comentario
                public class {|#0:ClienteService|}
                {
                }
            }
            """;

        var test = new CSharpAnalyzerTest<NoBlankLinesBetweenNamespaceAndClassBracesRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R017)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("No debe haber líneas en blanco entre la llave de apertura del namespace y la primera clase, incluso si hay comentarios o documentación."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Block_scoped_namespace_with_blank_line_after_comment_before_class_reports()
    {
        var code = """
            namespace Application.Services
            {
                // Comentario

                public class {|#0:ClienteService|}
                {
                }
            }
            """;

        var test = new CSharpAnalyzerTest<NoBlankLinesBetweenNamespaceAndClassBracesRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R017)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("No debe haber líneas en blanco entre la llave de apertura del namespace y la primera clase, incluso si hay comentarios o documentación."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Block_scoped_namespace_with_blank_line_before_close_brace_reports()
    {
        var code = """
            namespace Application.Services
            {
                public class ClienteService
                {
                }

            {|#0:}|}
            """;

        var test = new CSharpAnalyzerTest<NoBlankLinesBetweenNamespaceAndClassBracesRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R017)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("No debe haber líneas en blanco entre la última clase y la llave de cierre del namespace, incluso si hay comentarios o documentación."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Block_scoped_namespace_with_comment_immediately_before_close_brace_is_clean()
    {
        var code = """
            namespace Application.Services
            {
                public class ClienteService
                {
                }
                // Fin del archivo
            }
            """;

        var test = new CSharpAnalyzerTest<NoBlankLinesBetweenNamespaceAndClassBracesRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Block_scoped_namespace_with_blank_line_before_comment_before_close_brace_reports()
    {
        var code = """
            namespace Application.Services
            {
                public class ClienteService
                {
                }

                // Fin del archivo
            {|#0:}|}
            """;

        var test = new CSharpAnalyzerTest<NoBlankLinesBetweenNamespaceAndClassBracesRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R017)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("No debe haber líneas en blanco entre la última clase y la llave de cierre del namespace, incluso si hay comentarios o documentación."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Block_scoped_namespace_with_blank_line_after_comment_before_close_brace_reports()
    {
        var code = """
            namespace Application.Services
            {
                public class ClienteService
                {
                }
                // Fin del archivo

            {|#0:}|}
            """;

        var test = new CSharpAnalyzerTest<NoBlankLinesBetweenNamespaceAndClassBracesRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R017)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("No debe haber líneas en blanco entre la última clase y la llave de cierre del namespace, incluso si hay comentarios o documentación."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task File_scoped_namespace_is_clean()
    {
        var code = """
            namespace Application.Services;

            public class ClienteService
            {
            }
            """;

        var test = new CSharpAnalyzerTest<NoBlankLinesBetweenNamespaceAndClassBracesRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }
}