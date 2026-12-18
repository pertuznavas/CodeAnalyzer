using CodeAnalyzer.Tests.Verifiers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

/// <summary>
/// Tests para la regla <see cref="RuleIds.R001"/> – Nombre de variable sin significado.
/// Convención: los fragmentos de código marcados con el ID de la regla indican
/// dónde se espera el diagnóstico.
/// </summary>
public class MeaninglessVariableNameRuleTests
{
    // ── Casos que DEBEN reportar diagnóstico ──────────────────────────────────

    [Fact]
    public async Task SingleLetterVariable_ShouldReport()
    {
        const string source = $$"""
    class C
    {
        void M()
        {
            var {|{{RuleIds.R001}}:x|} = 42;
        }
    }
    """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task ForbiddenName_Foo_ShouldReport()
    {
        const string source = $$"""
    class C
    {
        void M()
        {
            string {|{{RuleIds.R001}}:foo|} = "hello";
        }
    }
    """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task ForbiddenName_Abc_ShouldReport()
    {
        const string source = $$"""
    class C
    {
        void M()
        {
            int {|{{RuleIds.R001}}:abc|} = 1;
        }
    }
    """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task ConfiguredForbiddenName_ShouldReport()
    {
        const string source = $$"""
    class C
    {
        void M()
        {
            object {|{{RuleIds.R001}}:dto|} = new();
        }
    }
    """;

        const string analyzerConfig = """
            {
              "DefaultSeverity": "Warning",
              "Rules": [
                {
                  "RuleId": "CA001",
                  "Severity": "Error",
                  "Enabled": true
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
                  "RuleId": "CA034",
                  "Severity": "Warning",
                  "Enabled": false
                }
              ],
              "RuleOptions": {
                "CA001": {
                  "UseDefaultForbiddenNames": true,
                  "ForbiddenNames": ["dto"]
                }
              }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source, analyzerConfig);
    }

    [Fact]
    public async Task SingleLetterMethodParameter_ShouldReport()
    {
        const string source = $$"""
            class C
            {
                void M(int {|{{RuleIds.R001}}:n|}) { }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task ForbiddenToken_InsideVariable_ShouldReport()
    {
        const string source = $$"""
            class C
            {
                void M()
                {
                    string {|{{RuleIds.R001}}:comentarioInput|} = "hello";
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task ForbiddenToken_AtStartOfParameter_ShouldReport()
    {
        const string source = $$"""
            class C
            {
                void M(string {|{{RuleIds.R001}}:inputComentario|}) { }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task LeadingUnderscore_WithForbiddenToken_ShouldReport()
    {
        const string source = $$"""
            class C
            {
                void M()
                {
                    string {|{{RuleIds.R001}}:_comentarioInput|} = "hello";
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task LeadingUnderscore_WithExactForbiddenName_ShouldReport()
    {
        const string source = $$"""
            class C
            {
                void M()
                {
                    string {|{{RuleIds.R001}}:_input|} = "hello";
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task SingleLetterVariable_ShouldReportAsError()
    {
        const string source = """
            class C
            {
                void M()
                {
                    var x = 42;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            source,
            AnalyzerVerifier.Diagnostic(RuleIds.R001)
                .WithSpan(5, 13, 5, 14)
                .WithArguments("x"));
    }

    // ── Casos que NO deben reportar diagnóstico ───────────────────────────────

    [Fact]
    public async Task DescriptiveName_ShouldNotReport()
    {
        const string source = """
            class C
            {
                void M()
                {
                    int customerAge = 30;
                    string productName = "Widget";
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task TemplateRenderer_ShouldNotReport()
    {
        const string source = """
            class C
            {
                void M()
                {
                    var templateRenderer = new object();
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task LoopCounter_i_ShouldNotReport()
    {
        const string source = """
            class C
            {
                void M()
                {
                    for (int i = 0; i < 10; i++) { }
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task LambdaParameter_SingleLetter_ShouldReport()
    {
        const string source = $$"""
            using System.Linq;
            using System.Collections.Generic;
            class C
            {
                void M()
                {
                    var numbers = new List<int> { 1, 2, 3 };
                    var result = numbers.Where({|{{RuleIds.R001}}:x|} => x > 1);
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task PrivateField_WithUnderscore_ShouldNotReport()
    {
        const string source = """
            class C
            {
                private int _x = 0;
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task OverrideEquals_ObjParameter_ShouldNotReport()
    {
        const string source = """
            class C
            {
                public override bool Equals(object? obj) => base.Equals(obj);
                public override int GetHashCode() => 0;
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task OperatorOverload_LeftAndRight_ShouldNotReport()
    {
        const string source = """
            class C
            {
                public static C operator +(C left, C right) => left;
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task EventHandlerSenderAndE_ShouldNotReport()
    {
        const string source = """
            using System;

            class C
            {
                void OnChanged(object sender, EventArgs e)
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task DisabledDefaultForbiddenNames_ShouldAllowHardcodedDefaultName()
    {
        const string source = """
            class C
            {
                void M()
                {
                    string foo = "hello";
                }
            }
            """;

        const string analyzerConfig = """
            {
              "DefaultSeverity": "Warning",
              "Rules": [
                {
                  "RuleId": "CA001",
                  "Severity": "Error",
                  "Enabled": true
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
                  "RuleId": "CA034",
                  "Severity": "Warning",
                  "Enabled": false
                }
              ],
              "RuleOptions": {
                "CA001": {
                  "UseDefaultForbiddenNames": false,
                  "ForbiddenNames": ["dto"]
                }
              }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source, analyzerConfig);
    }
}

// ── Helper de verificación ────────────────────────────────────────────────────

file static class AnalyzerVerifier
{
    private const string AnalyzerConfig = """
        {
          "DefaultSeverity": "Warning",
          "SharedRuleOptions": {
            "MeaninglessNameRules": {
              "ForbiddenNames": [ "item", "output", "input", "table", "row", "column", "tabla", "fila", "columna" ]
            }
          },
          "Rules": [
            {
              "RuleId": "CA001",
              "Severity": "Error",
              "Enabled": true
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
              "RuleId": "CA034",
              "Severity": "Warning",
              "Enabled": false
            }
          ]
        }
        """;

    public static DiagnosticResult Diagnostic(string diagnosticId)
        => new(diagnosticId, DiagnosticSeverity.Error);

    public static Task VerifyAnalyzerAsync(string source)
    {
        var test = CreateTest(source);
        return test.RunAsync();
    }

    public static Task VerifyAnalyzerAsync(string source, params DiagnosticResult[] expected)
    {
        var test = CreateTest(source);
        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }

    public static Task VerifyAnalyzerAsync(string source, string analyzerConfig, params DiagnosticResult[] expected)
    {
        var test = CreateTest(source, analyzerConfig);
        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }

    private static CSharpAnalyzerTest<CodeAnalyzer, DefaultVerifier> CreateTest(string source)
        => CreateTest(source, AnalyzerConfig);

    private static CSharpAnalyzerTest<CodeAnalyzer, DefaultVerifier> CreateTest(string source, string analyzerConfig)
    {
        var test = new CSharpAnalyzerTest<CodeAnalyzer, DefaultVerifier>
        {
            TestCode = source
        };

        test.TestState.AdditionalFiles.Add(("analyzer-config.json", analyzerConfig));
        test.DisabledDiagnostics.AddRange(RuleIsolation.OtherRuleIds(RuleIds.R001));
        return test;
    }
}
