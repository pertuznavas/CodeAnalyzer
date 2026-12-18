using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

public class MeaninglessSymbolNameRuleTests
{
    [Fact]
    public async Task MultipleSymbolKinds_ShouldReport()
    {
        const string source = $$"""
            using System;

            namespace {|{{RuleIds.R034}}:Comments.Input|};

            public record {|{{RuleIds.R034}}:CommentInput|};

            public interface {|{{RuleIds.R034}}:IInputRepository|}
            {
            }

            public struct {|{{RuleIds.R034}}:InputPayload|}
            {
            }

            public enum {|{{RuleIds.R034}}:InputType|}
            {
                Default
            }

            public class CommentService
            {
                public string {|{{RuleIds.R034}}:ComentarioInput|} { get; set; } = string.Empty;
                private readonly object {|{{RuleIds.R034}}:_comentarioInput|} = new();
                public event EventHandler? {|{{RuleIds.R034}}:InputChanged|};

                public void {|{{RuleIds.R034}}:BuildInput|}()
                {
                    void {|{{RuleIds.R034}}:NormalizeInput|}() { }
                    NormalizeInput();
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task MeaningfulInterfaceAndField_ShouldNotReport()
    {
        const string source = """
            namespace Comments.Services;

            public interface ICommentRepository
            {
            }

            public class CommentService
            {
                private readonly object _commentRepository = new();
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task AnalyzeFieldsFalse_ShouldIgnoreField()
    {
        const string source = """
            public class CommentService
            {
                private readonly object _comentarioInput = new();
            }
            """;

        const string analyzerConfig = """
            {
              "SharedRuleOptions": {
                "MeaninglessNameRules": {
                  "ForbiddenNames": [ "input" ]
                }
              },
              "Rules": [
                {
                  "RuleId": "CA034",
                  "Severity": "Error",
                  "Enabled": true
                }
              ],
              "RuleOptions": {
                "CA034": {
                  "AnalyzeFields": false
                }
              }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source, analyzerConfig);
    }

    [Fact]
    public async Task AnalyzePropertiesFalse_ShouldIgnoreProperty()
    {
        const string source = """
            public class CommentService
            {
                public string ComentarioInput { get; set; } = string.Empty;
            }
            """;

        const string analyzerConfig = """
            {
              "SharedRuleOptions": {
                "MeaninglessNameRules": {
                  "ForbiddenNames": [ "input" ]
                }
              },
              "Rules": [
                {
                  "RuleId": "CA034",
                  "Severity": "Error",
                  "Enabled": true
                }
              ],
              "RuleOptions": {
                "CA034": {
                  "AnalyzeProperties": false
                }
              }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source, analyzerConfig);
    }

    [Fact]
    public async Task RuleSpecificForbiddenNames_ShouldReport()
    {
        const string source = $$"""
            public class {|{{RuleIds.R034}}:CommentPayload|}
            {
            }
            """;

        const string analyzerConfig = """
            {
              "Rules": [
                {
                  "RuleId": "CA034",
                  "Severity": "Error",
                  "Enabled": true
                }
              ],
              "RuleOptions": {
                "CA034": {
                  "ForbiddenNames": [ "payload" ]
                }
              }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source, analyzerConfig);
    }

    [Fact]
    public async Task UseDefaultForbiddenNamesFalse_ShouldStillHonorSharedForbiddenNames()
    {
        const string source = $$"""
            public class {|{{RuleIds.R034}}:InputManager|}
            {
            }
            """;

        const string analyzerConfig = """
            {
              "SharedRuleOptions": {
                "MeaninglessNameRules": {
                  "ForbiddenNames": [ "input" ]
                }
              },
              "Rules": [
                {
                  "RuleId": "CA034",
                  "Severity": "Error",
                  "Enabled": true
                }
              ],
              "RuleOptions": {
                "CA034": {
                  "UseDefaultForbiddenNames": false
                }
              }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source, analyzerConfig);
    }
}

file static class AnalyzerVerifier
{
    private const string AnalyzerConfig = """
        {
          "SharedRuleOptions": {
            "MeaninglessNameRules": {
              "ForbiddenNames": [ "item", "output", "input", "table", "row", "column", "tabla", "fila", "columna" ]
            }
          },
          "Rules": [
            {
              "RuleId": "CA034",
              "Severity": "Error",
              "Enabled": true
            }
          ]
        }
        """;

    public static Task VerifyAnalyzerAsync(string source)
    {
        var test = CreateTest(source);
        return test.RunAsync();
    }

    public static Task VerifyAnalyzerAsync(string source, string analyzerConfig, params DiagnosticResult[] expected)
    {
        var test = CreateTest(source, analyzerConfig);
        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }

    private static CSharpAnalyzerTest<MeaninglessSymbolNameRule, DefaultVerifier> CreateTest(string source)
        => CreateTest(source, AnalyzerConfig);

    private static CSharpAnalyzerTest<MeaninglessSymbolNameRule, DefaultVerifier> CreateTest(string source, string analyzerConfig)
    {
        var test = new CSharpAnalyzerTest<MeaninglessSymbolNameRule, DefaultVerifier>
        {
            TestCode = source
        };

        test.TestState.AdditionalFiles.Add(("analyzer-config.json", analyzerConfig));
        return test;
    }
}
