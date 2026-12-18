using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

public sealed class UseEnumerableExtensionsIsNullOrEmptyRuleTests
{
    [Fact]
    public async Task Should_report_manual_null_or_count_check()
    {
        const string code = """
            using System.Collections.Generic;

            public class InventoryService
            {
                public bool HasNoItems(List<int>? items)
                {
                    return {|#0:items == null || items.Count == 0|};
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            code,
            "Services/InventoryService.cs",
            AnalyzerVerifier.Diagnostic(RuleIds.R030)
                .WithLocation(0)
                .WithArguments("items"));
    }

    [Fact]
    public async Task Should_report_manual_null_or_any_check()
    {
        const string code = """
            using System.Collections.Generic;
            using System.Linq;

            public class InventoryService
            {
                public bool HasNoItems(IEnumerable<int>? items)
                {
                    return {|#0:items is null || !items.Any()|};
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            code,
            "Services/InventoryService.cs",
            AnalyzerVerifier.Diagnostic(RuleIds.R030)
                .WithLocation(0)
                .WithArguments("items"));
    }

    [Fact]
    public async Task Should_report_manual_null_or_length_check_for_arrays()
    {
        const string code = """
            public class InventoryService
            {
                public bool HasNoItems(int[]? items)
                {
                    return {|#0:items == null || items.Length == 0|};
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            code,
            "Services/InventoryService.cs",
            AnalyzerVerifier.Diagnostic(RuleIds.R030)
                .WithLocation(0)
                .WithArguments("items"));
    }

    [Fact]
    public async Task Should_not_report_when_different_targets_are_used()
    {
        const string code = """
            using System.Collections.Generic;

            public class InventoryService
            {
                public bool HasNoItems(List<int>? items, List<int>? backupItems)
                {
                    return items == null || backupItems.Count == 0;
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(code, "Services/InventoryService.cs");
    }

    [Fact]
    public async Task Should_not_report_when_using_extension_method()
    {
        const string code = """
            using System.Collections.Generic;
            using Backend.Config.Utils.Extensions;

            public class InventoryService
            {
                public bool HasNoItems(List<int>? items)
                {
                    return items.IsNullOrEmpty();
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(code, "Services/InventoryService.cs");
    }

    [Fact]
    public async Task Should_not_report_inside_enumerable_extensions_implementation()
    {
        const string code = """
            namespace Backend.Config.Utils.Extensions;

            public static class EnumerableExtensions
            {
                public static bool IsNullOrEmpty<T>(this System.Collections.Generic.IEnumerable<T>? items)
                {
                    return items is null || !System.Linq.Enumerable.Any(items);
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            code,
            "Config/Utils/Extensions/EnumerableExtensions.cs",
            includeEnumerableExtensionsStub: false);
    }

    [Fact]
    public async Task Should_not_report_when_path_is_excluded()
    {
        const string code = """
            using System.Collections.Generic;

            public class LegacyInventoryService
            {
                public bool HasNoItems(List<int>? items)
                {
                    return items == null || items.Count == 0;
                }
            }
            """;

        const string config = """
            {
              "DefaultSeverity": "Warning",
              "Rules": [
                {
                  "RuleId": "CA030",
                  "Severity": "Warning",
                  "Enabled": true,
                  "ExcludePaths": [ "Legacy" ]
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

        await AnalyzerVerifier.VerifyAnalyzerAsync(code, "Legacy/LegacyInventoryService.cs", config);
    }
}

file static class AnalyzerVerifier
{
    private const string DefaultAnalyzerConfig = """
        {
          "DefaultSeverity": "Warning",
          "Rules": [
            {
              "RuleId": "CA030",
              "Severity": "Warning",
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

    private const string EnumerableExtensionsStub = """
        namespace Backend.Config.Utils.Extensions;

        public static class EnumerableExtensions
        {
            public static bool IsNullOrEmpty<T>(this System.Collections.Generic.IEnumerable<T>? items)
            {
                if (items is null)
                    return true;

                return !System.Linq.Enumerable.Any(items);
            }
        }
        """;

    public static DiagnosticResult Diagnostic(string diagnosticId)
        => new(diagnosticId, DiagnosticSeverity.Warning);

    public static Task VerifyAnalyzerAsync(string source, string filePath, params DiagnosticResult[] expected)
        => VerifyAnalyzerAsync(source, filePath, DefaultAnalyzerConfig, expected);

    public static Task VerifyAnalyzerAsync(string source, string filePath, string analyzerConfig, params DiagnosticResult[] expected)
        => VerifyAnalyzerAsync(source, filePath, analyzerConfig, includeEnumerableExtensionsStub: true, expected);

    public static Task VerifyAnalyzerAsync(
        string source,
        string filePath,
        bool includeEnumerableExtensionsStub,
        params DiagnosticResult[] expected)
        => VerifyAnalyzerAsync(source, filePath, DefaultAnalyzerConfig, includeEnumerableExtensionsStub, expected);

    private static Task VerifyAnalyzerAsync(
        string source,
        string filePath,
        string analyzerConfig,
        bool includeEnumerableExtensionsStub,
        params DiagnosticResult[] expected)
    {
        var test = new CSharpAnalyzerTest<CodeAnalyzer, DefaultVerifier>
        {
            ReferenceAssemblies = ReferenceAssemblies.Net.Net90
        };

        test.TestState.Sources.Add((filePath, source));
        if (includeEnumerableExtensionsStub)
            test.TestState.Sources.Add(("Config/Utils/Extensions/EnumerableExtensions.cs", EnumerableExtensionsStub));
        test.TestState.AdditionalFiles.Add(("analyzer-config.json", analyzerConfig));
        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }
}
