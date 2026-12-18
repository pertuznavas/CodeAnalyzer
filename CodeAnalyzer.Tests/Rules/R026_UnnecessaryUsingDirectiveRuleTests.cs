using CodeAnalyzer.Tests.Verifiers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

public sealed class UnnecessaryUsingDirectiveRuleTests
{
    [Fact]
    public async Task Should_report_unused_using_as_error()
    {
        const string code = """
            using System;

            public class C
            {
                public int Id { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            code,
            "Services/C.cs",
            AnalyzerVerifier.Diagnostic(RuleIds.R026)
                .WithSpan("Services/C.cs", 1, 1, 1, 14)
                .WithArguments("System"));
    }

    [Fact]
    public async Task Should_not_report_required_using()
    {
        const string code = """
            using System;

            public class C
            {
                public Guid Id { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(code, "Services/C.cs");
    }

    [Fact]
    public async Task Should_not_report_when_path_is_excluded()
    {
        const string code = """
            using System;

            public class C
            {
                public int Id { get; set; }
            }
            """;

        const string config = """
            {
              "DefaultSeverity": "Warning",
              "Rules": [
                {
                  "RuleId": "CA026",
                  "Severity": "Error",
                  "Enabled": true,
                  "ExcludePaths": [ "Generated" ]
                },
                {
                  "RuleId": "CA015",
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

        await AnalyzerVerifier.VerifyAnalyzerAsync(code, "Generated/C.cs", config);
    }

    [Fact]
    public async Task Should_report_alias_using_when_unused()
    {
        const string code = """
            using ProjectDate = System.DateTime;

            public class C
            {
                public int Id { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            code,
            "Services/C.cs",
            AnalyzerVerifier.Diagnostic(RuleIds.R026)
                .WithSpan("Services/C.cs", 1, 1, 1, 37)
                .WithArguments("ProjectDate"));
    }
}

file static class AnalyzerVerifier
{
    private const string DefaultAnalyzerConfig = """
        {
          "DefaultSeverity": "Warning",
          "Rules": [
            {
              "RuleId": "CA026",
              "Severity": "Error",
              "Enabled": true
            },
            {
              "RuleId": "CA003",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA015",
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
        => new(diagnosticId, DiagnosticSeverity.Error);

    public static Task VerifyAnalyzerAsync(string source, string filePath, params DiagnosticResult[] expected)
        => VerifyAnalyzerAsync(source, filePath, DefaultAnalyzerConfig, expected);

    public static Task VerifyAnalyzerAsync(string source, string filePath, string analyzerConfig, params DiagnosticResult[] expected)
    {
        var test = new CSharpAnalyzerTest<CodeAnalyzer, DefaultVerifier>
        {
            ReferenceAssemblies = ReferenceAssemblies.Net.Net90,
            CompilerDiagnostics = CompilerDiagnostics.None
        };

        test.TestState.Sources.Add((filePath, source));
        test.TestState.AdditionalFiles.Add(("analyzer-config.json", analyzerConfig));
        test.DisabledDiagnostics.AddRange(RuleIsolation.OtherRuleIds(RuleIds.R026));
        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }
}
