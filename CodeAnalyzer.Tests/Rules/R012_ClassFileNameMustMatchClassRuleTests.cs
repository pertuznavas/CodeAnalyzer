using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = CSharpAnalyzerVerifier<ClassFileNameMustMatchClassRule, DefaultVerifier>;

public class ClassFileNameMustMatchClassRuleTests
{
    private const string DefaultAnalyzerConfig = """
        {
          "Enabled": true,
          "DefaultSeverity": "Warning",
          "Rules": [
            {
              "RuleId": "CA012",
              "Severity": "Warning",
              "Enabled": true
            }
          ]
        }
        """;

    private static CSharpAnalyzerTest<ClassFileNameMustMatchClassRule, DefaultVerifier> CreateTest(
        string code,
        string filePath,
        string? analyzerConfig = null)
    {
        var test = new CSharpAnalyzerTest<ClassFileNameMustMatchClassRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add((filePath, code));
        test.TestState.AdditionalFiles.Add(("analyzer-config.json", analyzerConfig ?? DefaultAnalyzerConfig));
        return test;
    }

    [Fact]
    public async Task Regular_class_with_matching_file_name_is_clean()
    {
        var code = """
            public class ClienteService
            {
            }
            """;

        var test = CreateTest(code, "Services/ClienteService.cs");

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Regular_class_with_different_file_name_reports()
    {
        var code = """
            public class {|#0:ClienteService|}
            {
            }
            """;

        var test = CreateTest(code, "Services/ServicioCliente.cs");

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R012)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("La clase 'ClienteService' debe estar en el archivo 'ClienteService.cs'."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Partial_class_in_main_file_is_clean()
    {
        var code = """
            public partial class ClienteController
            {
            }
            """;

        var test = CreateTest(code, "Controllers/ClienteController.cs");

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Partial_class_in_secondary_file_with_main_file_is_clean()
    {
        var mainCode = """
            public partial class ClienteController
            {
            }
            """;

        var secondaryCode = """
            public partial class ClienteController
            {
                public void Get()
                {
                }
            }
            """;

        var test = new CSharpAnalyzerTest<ClassFileNameMustMatchClassRule, DefaultVerifier>
        {
            TestCode = secondaryCode,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Controllers/ClienteController.cs", mainCode));
        test.TestState.Sources.Add(("Controllers/ClienteController.Get.cs", secondaryCode));

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Partial_class_in_secondary_file_without_main_file_reports()
    {
        var secondaryCode = """
            public partial class {|#0:ClienteController|}
            {
                public void Get()
                {
                }
            }
            """;

        var test = new CSharpAnalyzerTest<ClassFileNameMustMatchClassRule, DefaultVerifier>
        {
            TestCode = secondaryCode,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Controllers/ClienteController.Get.cs", secondaryCode));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R012)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("La clase partial 'ClienteController' tiene una parte secundaria en 'ClienteController.Get.cs', pero no existe su archivo principal 'ClienteController.cs'."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Partial_class_with_invalid_secondary_file_name_reports()
    {
        var mainCode = """
            public partial class ClienteController
            {
            }
            """;

        var secondaryCode = """
            public partial class {|#0:ClienteController|}
            {
            }
            """;

        var test = new CSharpAnalyzerTest<ClassFileNameMustMatchClassRule, DefaultVerifier>
        {
            TestCode = secondaryCode,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Controllers/ClienteController.cs", mainCode));
        test.TestState.Sources.Add(("Controllers/ClienteControllerExtra.cs", secondaryCode));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R012)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("La clase partial 'ClienteController' debe estar en 'ClienteController.cs' o en un archivo con formato 'ClienteController.Subparte.cs'."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Partial_class_with_empty_secondary_segment_reports()
    {
        var mainCode = """
            public partial class ClienteController
            {
            }
            """;

        var secondaryCode = """
            public partial class {|#0:ClienteController|}
            {
            }
            """;

        var test = new CSharpAnalyzerTest<ClassFileNameMustMatchClassRule, DefaultVerifier>
        {
            TestCode = secondaryCode,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Controllers/ClienteController.cs", mainCode));
        test.TestState.Sources.Add(("Controllers/ClienteController..Get.cs", secondaryCode));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R012)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("La clase partial 'ClienteController' debe estar en 'ClienteController.cs' o en un archivo con formato 'ClienteController.Subparte.cs'."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Nested_class_is_ignored()
    {
        var code = """
            public class ClienteService
            {
                public class Helper
                {
                }
            }
            """;

        var test = new CSharpAnalyzerTest<ClassFileNameMustMatchClassRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Services/ClienteService.cs", code));

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Partial_class_with_multiple_secondary_segments_is_clean()
    {
        var mainCode = """
            public partial class ClienteController
            {
            }
            """;

        var secondaryCode = """
            public partial class ClienteController
            {
            }
            """;

        var test = new CSharpAnalyzerTest<ClassFileNameMustMatchClassRule, DefaultVerifier>
        {
            TestCode = secondaryCode,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Controllers/ClienteController.cs", mainCode));
        test.TestState.Sources.Add(("Controllers/ClienteController.Get.ById.cs", secondaryCode));

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Multiple_regular_classes_in_same_file_report_the_one_with_wrong_name()
    {
        var code = """
            public class ArchivoCorrecto
            {
            }

            public class {|#0:SegundaClase|}
            {
            }
            """;

        var test = new CSharpAnalyzerTest<ClassFileNameMustMatchClassRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Common/ArchivoCorrecto.cs", code));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R012)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("La clase 'SegundaClase' debe estar en el archivo 'SegundaClase.cs'."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Rule_should_not_report_when_analyzer_is_globally_disabled()
    {
        var code = """
            public class {|#0:ClienteService|}
            {
            }
            """;

        const string analyzerConfig = """
            {
              "Enabled": false,
              "DefaultSeverity": "Warning",
              "Rules": [
                {
                  "RuleId": "CA012",
                  "Severity": "Warning",
                  "Enabled": true
                }
              ]
            }
            """;

        var test = CreateTest(code, "Services/ServicioCliente.cs", analyzerConfig);

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Rule_should_not_report_when_file_is_outside_global_scope()
    {
        var code = """
            public class {|#0:ClienteService|}
            {
            }
            """;

        const string analyzerConfig = """
            {
              "Enabled": true,
              "DefaultSeverity": "Warning",
              "IncludePaths": [ "Modules/CarteraActiva" ],
              "Rules": [
                {
                  "RuleId": "CA012",
                  "Severity": "Warning",
                  "Enabled": true
                }
              ]
            }
            """;

        var test = CreateTest(code, "Modules/AuditLog/Services/ServicioCliente.cs", analyzerConfig);

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }
}
