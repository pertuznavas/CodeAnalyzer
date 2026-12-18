using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = CSharpAnalyzerVerifier<FileScopedNamespaceMustBeIsolatedRule, DefaultVerifier>;

public class FileScopedNamespaceMustBeIsolatedRuleTests
{
    [Fact]
    public async Task Namespace_with_usings_and_exactly_one_blank_line_before_and_after_is_clean()
    {
        var code = """
            using System;
            using System.Linq;

            namespace Application.Services;

            public class ClienteService
            {
            }
            """;

        var test = new CSharpAnalyzerTest<FileScopedNamespaceMustBeIsolatedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Namespace_without_usings_on_first_line_and_one_blank_line_before_class_is_clean()
    {
        var code = """
            namespace Application.Services;

            public class ClienteService
            {
            }
            """;

        var test = new CSharpAnalyzerTest<FileScopedNamespaceMustBeIsolatedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Namespace_with_comment_between_usings_and_namespace_without_blank_lines_is_clean()
    {
        var code = """
            using System;
            using System.Linq;
            // comentario
            namespace Application.Services;

            public class ClienteService
            {
            }
            """;

        var test = new CSharpAnalyzerTest<FileScopedNamespaceMustBeIsolatedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Namespace_with_documentation_between_namespace_and_class_without_blank_lines_is_clean()
    {
        var code = """
            namespace Application.Services;
            /// <summary>
            /// Servicio.
            /// </summary>
            public class ClienteService
            {
            }
            """;

        var test = new CSharpAnalyzerTest<FileScopedNamespaceMustBeIsolatedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Namespace_without_usings_not_on_first_line_reports()
    {
        var code = """

            {|#0:namespace|} Application.Services;

            public class ClienteService
            {
            }
            """;

        var test = new CSharpAnalyzerTest<FileScopedNamespaceMustBeIsolatedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R018)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Si el archivo no tiene usings, el namespace debe estar en la primera línea."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Namespace_with_usings_without_blank_line_before_reports()
    {
        var code = """
            using System;
            using System.Linq;
            {|#0:namespace|} Application.Services;

            public class ClienteService
            {
            }
            """;

        var test = new CSharpAnalyzerTest<FileScopedNamespaceMustBeIsolatedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R018)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Entre los usings y el namespace debe haber exactamente una línea en blanco o un bloque contiguo de comentarios/documentación XML sin líneas en blanco adicionales."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Namespace_with_two_blank_lines_after_usings_reports()
    {
        var code = """
            using System;
            using System.Linq;


            {|#0:namespace|} Application.Services;

            public class ClienteService
            {
            }
            """;

        var test = new CSharpAnalyzerTest<FileScopedNamespaceMustBeIsolatedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R018)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Entre los usings y el namespace debe haber exactamente una línea en blanco o un bloque contiguo de comentarios/documentación XML sin líneas en blanco adicionales."));

        await test.RunAsync();
    }

    [Fact]
    public async Task Namespace_with_blank_line_before_comment_between_usings_and_namespace_reports()
    {
        var code = """
            using System;
            using System.Linq;

            // comentario
            {|#0:namespace|} Application.Services;

            public class ClienteService
            {
            }
            """;

        var test = new CSharpAnalyzerTest<FileScopedNamespaceMustBeIsolatedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R018)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("No debe haber líneas en blanco adicionales entre los usings y el namespace cuando hay comentarios o documentación XML."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Namespace_with_blank_line_after_comment_between_usings_and_namespace_reports()
    {
        var code = """
            using System;
            using System.Linq;
            // comentario

            {|#0:namespace|} Application.Services;

            public class ClienteService
            {
            }
            """;

        var test = new CSharpAnalyzerTest<FileScopedNamespaceMustBeIsolatedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R018)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("No debe haber líneas en blanco adicionales entre los usings y el namespace cuando hay comentarios o documentación XML."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Namespace_without_blank_line_before_first_class_reports()
    {
        var code = """
            namespace Application.Services;
            public class {|#0:ClienteService|}
            {
            }
            """;

        var test = new CSharpAnalyzerTest<FileScopedNamespaceMustBeIsolatedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R018)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Entre el namespace y la primera clase debe haber exactamente una línea en blanco o un bloque contiguo de comentarios/documentación XML sin líneas en blanco adicionales."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Namespace_with_blank_line_before_comment_between_namespace_and_class_reports()
    {
        var code = """
            namespace Application.Services;

            /// <summary>
            /// Servicio.
            /// </summary>
            public class {|#0:ClienteService|}
            {
            }
            """;

        var test = new CSharpAnalyzerTest<FileScopedNamespaceMustBeIsolatedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R018)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("No debe haber líneas en blanco adicionales entre el namespace y la primera clase cuando hay comentarios o documentación XML."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Namespace_with_blank_line_after_comment_between_namespace_and_class_reports()
    {
        var code = """
            namespace Application.Services;
            /// <summary>
            /// Servicio.
            /// </summary>

            public class {|#0:ClienteService|}
            {
            }
            """;

        var test = new CSharpAnalyzerTest<FileScopedNamespaceMustBeIsolatedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R018)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("No debe haber líneas en blanco adicionales entre el namespace y la primera clase cuando hay comentarios o documentación XML."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Block_scoped_namespace_is_ignored()
    {
        var code = """
            using System;

            namespace Application.Services
            {
                public class ClienteService
                {
                }
            }
            """;

        var test = new CSharpAnalyzerTest<FileScopedNamespaceMustBeIsolatedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Namespace_with_xml_documentation_between_namespace_and_class_without_blank_lines_is_clean()
    {
        var code = """
        namespace Application.Services;
        /// <summary>
        /// Servicio.
        /// </summary>
        public class ClienteService
        {
        }
        """;

        var test = new CSharpAnalyzerTest<FileScopedNamespaceMustBeIsolatedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }
}