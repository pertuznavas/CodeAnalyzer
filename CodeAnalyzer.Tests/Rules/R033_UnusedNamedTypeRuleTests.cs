using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

public sealed class UnusedNamedTypeRuleTests
{
    [Fact]
    public async Task Should_report_internal_class_without_external_references()
    {
        const string code = """
            internal sealed class InventoryProjection
            {
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Modules/Inventory/InventoryProjection.cs", code),
            AnalyzerVerifier.Diagnostic(RuleIds.R033)
                .WithSpan("Modules/Inventory/InventoryProjection.cs", 1, 23, 1, 42)
                .WithArguments("La clase", "InventoryProjection"));
    }

    [Fact]
    public async Task Should_report_internal_interface_without_external_references()
    {
        const string code = """
            internal interface IInventoryProjection
            {
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Modules/Inventory/IInventoryProjection.cs", code),
            AnalyzerVerifier.Diagnostic(RuleIds.R033)
                .WithSpan("Modules/Inventory/IInventoryProjection.cs", 1, 20, 1, 40)
                .WithArguments("La interfaz", "IInventoryProjection"));
    }

    [Fact]
    public async Task Should_report_internal_record_without_external_references()
    {
        const string code = """
            internal record InventoryProjection(int Id, string Name);
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Modules/Inventory/InventoryProjection.cs", code),
            AnalyzerVerifier.Diagnostic(RuleIds.R033)
                .WithSpan("Modules/Inventory/InventoryProjection.cs", 1, 17, 1, 36)
                .WithArguments("El record", "InventoryProjection"));
    }

    [Fact]
    public async Task Should_report_internal_struct_without_external_references()
    {
        const string code = """
            internal struct Money
            {
                public decimal Value { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Modules/Inventory/Money.cs", code),
            AnalyzerVerifier.Diagnostic(RuleIds.R033)
                .WithSpan("Modules/Inventory/Money.cs", 1, 17, 1, 22)
                .WithArguments("El struct", "Money"));
    }

    [Fact]
    public async Task Should_not_report_type_referenced_by_object_creation()
    {
        const string declaration = """
            internal sealed class InventoryProjection
            {
            }
            """;

        const string usage = """
            public sealed class ProjectionFactory
            {
                public void Touch()
                {
                    var projection = new InventoryProjection();
                    _ = projection;
                }
            }
            """;

        const string consumer = """
            internal static class Program
            {
                private static void Main()
                {
                    new ProjectionFactory().Touch();
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Modules/Inventory/InventoryProjection.cs", declaration),
            ("Modules/Inventory/ProjectionFactory.cs", usage),
            ("Modules/Inventory/Program.cs", consumer));
    }

    [Fact]
    public async Task Should_not_report_interface_referenced_by_implementation()
    {
        const string contract = """
            internal interface IInventoryProjection
            {
            }
            """;

        const string implementation = """
            public sealed class InventoryProjection : IInventoryProjection
            {
            }
            """;

        const string consumer = """
            internal static class Program
            {
                private static void Main()
                {
                    _ = new InventoryProjection();
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Modules/Inventory/IInventoryProjection.cs", contract),
            ("Modules/Inventory/InventoryProjection.cs", implementation),
            ("Modules/Inventory/Program.cs", consumer));
    }

    [Fact]
    public async Task Should_report_type_with_only_self_references()
    {
        const string code = """
            internal sealed class Node
            {
                public Node? Next { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Modules/Graph/Node.cs", code),
            AnalyzerVerifier.Diagnostic(RuleIds.R033)
                .WithSpan("Modules/Graph/Node.cs", 1, 23, 1, 27)
                .WithArguments("La clase", "Node"));
    }

    [Fact]
    public async Task Should_report_public_type_without_internal_references_by_default()
    {
        const string code = """
            public sealed class PublicProjection
            {
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Modules/Public/PublicProjection.cs", code),
            AnalyzerVerifier.Diagnostic(RuleIds.R033)
                .WithSpan("Modules/Public/PublicProjection.cs", 1, 21, 1, 37)
                .WithArguments("La clase", "PublicProjection"));
    }

    [Fact]
    public async Task Should_not_report_public_type_when_option_is_disabled()
    {
        const string code = """
            public sealed class PublicProjection
            {
            }
            """;

        const string config = """
            {
              "DefaultSeverity": "Warning",
              "Rules": [
                {
                  "RuleId": "CA033",
                  "Severity": "Warning",
                  "Enabled": true
                }
              ],
              "RuleOptions": {
                "CA033": {
                  "ReportPublicTypes": false
                }
              }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Modules/Public/PublicProjection.cs", code),
            config);
    }

    [Fact]
    public async Task Should_not_report_extension_method_container()
    {
        const string code = """
            public static class InventoryExtensions
            {
                public static bool HasInventory(this string value)
                    => !string.IsNullOrWhiteSpace(value);
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(("Config/Utils/InventoryExtensions.cs", code));
    }

    [Fact]
    public async Task Should_not_report_program_type_with_main_method()
    {
        const string code = """
            internal static class Program
            {
                private static void Main()
                {
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(("Program.cs", code));
    }

    [Fact]
    public async Task Should_not_report_when_candidate_path_is_excluded()
    {
        const string code = """
            internal sealed class LegacyInventoryProjection
            {
            }
            """;

        const string config = """
            {
              "DefaultSeverity": "Warning",
              "Rules": [
                {
                  "RuleId": "CA033",
                  "Severity": "Warning",
                  "Enabled": true,
                  "ExcludePaths": [ "Legacy" ]
                }
              ]
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Legacy/LegacyInventoryProjection.cs", code),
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
              "RuleId": "CA033",
              "Severity": "Warning",
              "Enabled": true
            }
          ],
          "RuleOptions": {
            "CA033": {
              "ReportPublicTypes": true
            }
          }
        }
        """;

    public static DiagnosticResult Diagnostic(string diagnosticId)
        => new(diagnosticId, DiagnosticSeverity.Warning);

    public static Task VerifyAnalyzerAsync(
        params (string filePath, string source)[] sources)
        => VerifyAnalyzerAsync(sources, DefaultAnalyzerConfig);

    public static Task VerifyAnalyzerAsync(
        (string filePath, string source) source,
        DiagnosticResult expected)
        => VerifyAnalyzerAsync([source], DefaultAnalyzerConfig, expected);

    public static Task VerifyAnalyzerAsync(
        (string filePath, string source) source,
        string analyzerConfig)
        => VerifyAnalyzerAsync([source], analyzerConfig);

    public static Task VerifyAnalyzerAsync(
        (string filePath, string source) first,
        (string filePath, string source) second)
        => VerifyAnalyzerAsync([first, second], DefaultAnalyzerConfig);

    private static Task VerifyAnalyzerAsync(
        (string filePath, string source)[] sources,
        string? analyzerConfig,
        params DiagnosticResult[] expected)
    {
        var test = new CSharpAnalyzerTest<UnusedNamedTypeRule, DefaultVerifier>
        {
            ReferenceAssemblies = ReferenceAssemblies.Net.Net90
        };

        foreach (var (filePath, source) in sources)
            test.TestState.Sources.Add((filePath, source));

        if (!string.IsNullOrWhiteSpace(analyzerConfig))
            test.TestState.AdditionalFiles.Add(("analyzer-config.json", analyzerConfig));

        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }
}
