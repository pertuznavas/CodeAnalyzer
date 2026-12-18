using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

public sealed class ProbableQuadraticSearchInLoopRuleTests
{
    [Fact]
    public async Task Should_report_list_contains_inside_loop_with_loop_variable()
    {
        const string code = """
            using System.Collections.Generic;

            public class PermissionService
            {
                public bool HasMatchingPermission(List<Item> items, List<int> allowedIds)
                {
                    foreach (var item in items)
                    {
                        if ({|#0:allowedIds.Contains(item.Id)|})
                            return true;
                    }

                    return false;
                }
            }

            public sealed class Item
            {
                public int Id { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            code,
            "Services/PermissionService.cs",
            AnalyzerVerifier.Diagnostic(RuleIds.R031)
                .WithLocation(0)
                .WithArguments("Contains", "allowedIds"));
    }

    [Fact]
    public async Task Should_report_any_with_predicate_inside_loop()
    {
        const string code = """
            using System.Collections.Generic;
            using System.Linq;

            public class PermissionService
            {
                public bool HasMatchingPermission(List<Item> items, List<Permission> permissions)
                {
                    foreach (var item in items)
                    {
                        if ({|#0:permissions.Any(permission => permission.Id == item.Id)|})
                            return true;
                    }

                    return false;
                }
            }

            public sealed class Item
            {
                public int Id { get; set; }
            }

            public sealed class Permission
            {
                public int Id { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            code,
            "Services/PermissionService.cs",
            AnalyzerVerifier.Diagnostic(RuleIds.R031)
                .WithLocation(0)
                .WithArguments("Any", "permissions"));
    }

    [Fact]
    public async Task Should_report_where_any_chain_inside_loop()
    {
        const string code = """
            using System.Collections.Generic;
            using System.Linq;

            public class PermissionService
            {
                public bool HasMatchingPermission(List<Item> items, List<Permission> permissions)
                {
                    foreach (var item in items)
                    {
                        if ({|#0:permissions.Where(permission => permission.Id == item.Id).Any()|})
                            return true;
                    }

                    return false;
                }
            }

            public sealed class Item
            {
                public int Id { get; set; }
            }

            public sealed class Permission
            {
                public int Id { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            code,
            "Services/PermissionService.cs",
            AnalyzerVerifier.Diagnostic(RuleIds.R031)
                .WithLocation(0)
                .WithArguments("Any", "permissions"));
    }

    [Fact]
    public async Task Should_not_report_hashset_contains_inside_loop()
    {
        const string code = """
            using System.Collections.Generic;

            public class PermissionService
            {
                public bool HasMatchingPermission(List<Item> items, HashSet<int> allowedIds)
                {
                    foreach (var item in items)
                    {
                        if (allowedIds.Contains(item.Id))
                            return true;
                    }

                    return false;
                }
            }

            public sealed class Item
            {
                public int Id { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(code, "Services/PermissionService.cs");
    }

    [Fact]
    public async Task Should_not_report_contains_outside_loop()
    {
        const string code = """
            using System.Collections.Generic;

            public class PermissionService
            {
                public bool HasMatchingPermission(List<int> allowedIds, int id)
                    => allowedIds.Contains(id);
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(code, "Services/PermissionService.cs");
    }

    [Fact]
    public async Task Should_not_report_when_contains_does_not_depend_on_loop_variable()
    {
        const string code = """
            using System.Collections.Generic;

            public class PermissionService
            {
                public bool HasMatchingPermission(List<Item> items, List<int> allowedIds)
                {
                    foreach (var item in items)
                    {
                        if (allowedIds.Contains(5))
                            return true;
                    }

                    return false;
                }
            }

            public sealed class Item
            {
                public int Id { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(code, "Services/PermissionService.cs");
    }

    [Fact]
    public async Task Should_not_report_when_path_is_excluded()
    {
        const string code = """
            using System.Collections.Generic;

            public class PermissionService
            {
                public bool HasMatchingPermission(List<Item> items, List<int> allowedIds)
                {
                    foreach (var item in items)
                    {
                        if (allowedIds.Contains(item.Id))
                            return true;
                    }

                    return false;
                }
            }

            public sealed class Item
            {
                public int Id { get; set; }
            }
            """;

        const string config = """
            {
              "DefaultSeverity": "Warning",
              "Rules": [
                {
                  "RuleId": "CA031",
                  "Severity": "Warning",
                  "Enabled": true,
                  "ExcludePaths": [ "LegacyServices" ]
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

        await AnalyzerVerifier.VerifyAnalyzerAsync(code, "LegacyServices/PermissionService.cs", config);
    }
}

file static class AnalyzerVerifier
{
    private const string DefaultAnalyzerConfig = """
        {
          "DefaultSeverity": "Warning",
          "Rules": [
            {
              "RuleId": "CA031",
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

    public static DiagnosticResult Diagnostic(string diagnosticId)
        => new(diagnosticId, DiagnosticSeverity.Warning);

    public static Task VerifyAnalyzerAsync(string source, string filePath, params DiagnosticResult[] expected)
        => VerifyAnalyzerAsync(source, filePath, DefaultAnalyzerConfig, expected);

    public static Task VerifyAnalyzerAsync(string source, string filePath, string analyzerConfig, params DiagnosticResult[] expected)
    {
        var test = new CSharpAnalyzerTest<CodeAnalyzer, DefaultVerifier>
        {
            ReferenceAssemblies = ReferenceAssemblies.Net.Net90
        };

        test.TestState.Sources.Add((filePath, source));
        test.TestState.AdditionalFiles.Add(("analyzer-config.json", analyzerConfig));
        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }
}
