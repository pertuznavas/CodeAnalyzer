using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using CodeAnalyzer.Rules;

namespace CodeAnalyzer.Tests.Rules;

public sealed class RepeatedStringsWithinModuleShouldBeExtractedRuleTests
{
    [Fact]
    public async Task Should_report_repeated_string_within_same_module_across_files()
    {
        const string controller = """
            public class UsersController
            {
                public string GetStatus() => {|#0:"Usuario activo"|};
            }
            """;

        const string service = """
            public class UserService
            {
                public string BuildStatus() => {|#1:"Usuario activo"|};
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Modules/Users/Controllers/UsersController.cs", controller),
            ("Modules/Users/Services/UserService.cs", service),
            AnalyzerVerifier.Diagnostic(RuleIds.R032)
                .WithLocation(0)
                .WithArguments("Usuario activo", 2, "Users"),
            AnalyzerVerifier.Diagnostic(RuleIds.R032)
                .WithLocation(1)
                .WithArguments("Usuario activo", 2, "Users"));
    }

    [Fact]
    public async Task Should_not_report_same_string_across_different_modules()
    {
        const string users = """
            public class UsersController
            {
                public string GetStatus() => "Usuario activo";
            }
            """;

        const string comments = """
            public class CommentsController
            {
                public string GetStatus() => "Usuario activo";
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Modules/Users/Controllers/UsersController.cs", users),
            ("Modules/Comments/Controllers/CommentsController.cs", comments));
    }

    [Fact]
    public async Task Should_not_report_short_strings()
    {
        const string first = """
            public class UsersController
            {
                public string GetCode() => "OK";
            }
            """;

        const string second = """
            public class UserService
            {
                public string BuildCode() => "OK";
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Modules/Users/Controllers/UsersController.cs", first),
            ("Modules/Users/Services/UserService.cs", second));
    }

    [Fact]
    public async Task Should_report_direct_use_even_when_module_already_has_constant()
    {
        const string constants = """
            public static class UserConstants
            {
                public const string ActiveStatus = "Usuario activo";
            }
            """;

        const string service = """
            public class UserService
            {
                public string BuildStatus() => {|#0:"Usuario activo"|};
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Modules/Users/Utils/UserConstants.cs", constants),
            ("Modules/Users/Services/UserService.cs", service),
            AnalyzerVerifier.Diagnostic(RuleIds.R032)
                .WithLocation(0)
                .WithArguments("Usuario activo", 2, "Users"));
    }

    [Fact]
    public async Task Should_not_report_when_path_is_excluded()
    {
        const string controller = """
            public class UsersController
            {
                public string GetStatus() => "Usuario activo";
            }
            """;

        const string service = """
            public class UserService
            {
                public string BuildStatus() => "Usuario activo";
            }
            """;

        const string config = """
            {
              "DefaultSeverity": "Warning",
              "Rules": [
                {
                  "RuleId": "CA032",
                  "Severity": "Suggestion",
                  "Enabled": true,
                  "ExcludePaths": [ "Modules/Users" ]
                },
                {
                  "RuleId": "CA001",
                  "Severity": "Warning",
                  "Enabled": false
                },
                {
                  "RuleId": "CA003",
                  "Severity": "Warning",
                  "Enabled": false
                },
                {
                  "RuleId": "CA007",
                  "Severity": "Warning",
                  "Enabled": false
                },
                {
                  "RuleId": "CA012",
                  "Severity": "Warning",
                  "Enabled": false
                },
                {
                  "RuleId": "CA015",
                  "Severity": "Warning",
                  "Enabled": false
                },
                {
                  "RuleId": "CA018",
                  "Severity": "Warning",
                  "Enabled": false
                },
                {
                  "RuleId": "CA019",
                  "Severity": "Warning",
                  "Enabled": false
                },
                {
                  "RuleId": "CA023",
                  "Severity": "Warning",
                  "Enabled": false
                },
                {
                  "RuleId": "CA024",
                  "Severity": "Error",
                  "Enabled": false
                }
              ]
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            [("Modules/Users/Controllers/UsersController.cs", controller), ("Modules/Users/Services/UserService.cs", service)],
            config);
    }
}

file static class AnalyzerVerifier
{
    private const string DefaultAnalyzerConfig = """
        {
          "DefaultSeverity": "Warning",
          "Rules": [
            {
              "RuleId": "CA032",
              "Severity": "Suggestion",
              "Enabled": true
            },
            {
              "RuleId": "CA001",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA003",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA007",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA012",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA015",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA018",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA019",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA023",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA024",
              "Severity": "Error",
              "Enabled": false
            }
          ]
        }
        """;

    public static DiagnosticResult Diagnostic(string diagnosticId)
        => new(diagnosticId, DiagnosticSeverity.Info);

    public static Task VerifyAnalyzerAsync((string path, string source) source1, (string path, string source) source2, params DiagnosticResult[] expected)
        => VerifyAnalyzerAsync([source1, source2], DefaultAnalyzerConfig, expected);

    public static Task VerifyAnalyzerAsync((string path, string source)[] sources, string analyzerConfig, params DiagnosticResult[] expected)
    {
        var test = new CSharpAnalyzerTest<RepeatedStringsWithinModuleShouldBeExtractedRule, DefaultVerifier>
        {
            ReferenceAssemblies = ReferenceAssemblies.Net.Net90
        };

        foreach (var source in sources)
            test.TestState.Sources.Add(source);

        test.TestState.AdditionalFiles.Add(("analyzer-config.json", analyzerConfig));
        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }
}
