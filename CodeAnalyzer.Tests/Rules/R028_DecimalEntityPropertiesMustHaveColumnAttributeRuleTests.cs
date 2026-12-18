using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

public sealed class DecimalEntityPropertiesMustHaveColumnAttributeRuleTests
{
    [Fact]
    public async Task Should_report_decimal_property_in_entity_base_derived_entity()
    {
        const string entity = """
            public class InvoiceEntity : EntityBase
            {
                public decimal {|#0:Amount|} { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Entities/InvoiceEntity.cs", entity),
            AnalyzerVerifier.Diagnostic(RuleIds.R028)
                .WithLocation(0)
                .WithArguments("Amount", "InvoiceEntity"));
    }

    [Fact]
    public async Task Should_report_nullable_decimal_property_in_generic_entity_base_derived_entity()
    {
        const string entity = """
            public class InvoiceEntity : EntityBase<int>
            {
                public decimal? {|#0:Percentage|} { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Entities/InvoiceEntity.cs", entity),
            AnalyzerVerifier.Diagnostic(RuleIds.R028)
                .WithLocation(0)
                .WithArguments("Percentage", "InvoiceEntity"));
    }

    [Fact]
    public async Task Should_report_decimal_property_when_entity_inherits_indirectly_from_entity_base()
    {
        const string baseEntity = """
            public abstract class AuditableEntity : EntityBase
            {
                public long Id { get; set; }
            }
            """;

        const string entity = """
            public class InvoiceEntity : AuditableEntity
            {
                public decimal {|#0:Amount|} { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Entities/Bases/AuditableEntity.cs", baseEntity),
            ("Entities/InvoiceEntity.cs", entity),
            AnalyzerVerifier.Diagnostic(RuleIds.R028)
                .WithLocation(0)
                .WithArguments("Amount", "InvoiceEntity"));
    }

    [Fact]
    public async Task Should_not_report_when_money_column_attribute_is_present()
    {
        const string entity = """
            public class InvoiceEntity : EntityBase
            {
                [MoneyColumn]
                public decimal Amount { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(("Entities/InvoiceEntity.cs", entity));
    }

    [Fact]
    public async Task Should_not_report_when_percentage_column_attribute_is_present()
    {
        const string entity = """
            public class InvoiceEntity : EntityBase
            {
                [PercentageColumn]
                public decimal Percentage { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(("Entities/InvoiceEntity.cs", entity));
    }

    [Fact]
    public async Task Should_not_report_when_money_or_percenatage_column_attribute_is_present()
    {
        const string entity = """
            public class InvoiceEntity : EntityBase
            {
                [MoneyOrPercenatageColumn]
                public decimal Amount { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(("Entities/InvoiceEntity.cs", entity));
    }

    [Fact]
    public async Task Should_not_report_when_decimal_column_attribute_is_present()
    {
        const string entity = """
            public class InvoiceEntity : EntityBase
            {
                [DecimalColumnAttribute]
                public decimal Amount { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(("Entities/InvoiceEntity.cs", entity));
    }

    [Fact]
    public async Task Should_not_report_when_property_is_not_mapped()
    {
        const string entity = """
            public class InvoiceEntity : EntityBase
            {
                [NotMapped]
                public decimal ComputedAmount { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(("Entities/InvoiceEntity.cs", entity));
    }

    [Fact]
    public async Task Should_not_report_non_decimal_property()
    {
        const string entity = """
            public class InvoiceEntity : EntityBase
            {
                public int Amount { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(("Entities/InvoiceEntity.cs", entity));
    }

    [Fact]
    public async Task Should_not_report_entity_outside_entities_folder()
    {
        const string entity = """
            public class InvoiceEntity : EntityBase
            {
                public decimal Amount { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(("Services/InvoiceEntity.cs", entity));
    }

    [Fact]
    public async Task Should_not_report_class_inside_entities_that_does_not_inherit_entity_base()
    {
        const string entity = """
            public class InvoiceProjection
            {
                public decimal Amount { get; set; }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(("Entities/InvoiceProjection.cs", entity));
    }
}

file static class AnalyzerVerifier
{
    private const string DefaultAnalyzerConfig = """
        {
          "DefaultSeverity": "Warning",
          "Rules": [
            {
              "RuleId": "CA028",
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
              "RuleId": "CA018",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA024",
              "Severity": "Error",
              "Enabled": false
            },
            {
              "RuleId": "CA023",
              "Severity": "Warning",
              "Enabled": false
            }
          ]
        }
        """;

    private const string EntityBaseStub = """
        public abstract class EntityBase
        {
            public long Id { get; set; }
        }

        public abstract class EntityBase<TId>
        {
            public TId Id { get; set; } = default!;
        }
        """;

    private const string ColumnAttributeStubs = """
        [System.AttributeUsage(System.AttributeTargets.Property)]
        public sealed class MoneyColumnAttribute : System.Attribute { }

        [System.AttributeUsage(System.AttributeTargets.Property)]
        public sealed class MoneyOrPercenatageColumnAttribute : System.Attribute { }

        [System.AttributeUsage(System.AttributeTargets.Property)]
        public sealed class PercentageColumnAttribute : System.Attribute { }

        [System.AttributeUsage(System.AttributeTargets.Property)]
        public sealed class DecimalColumnAttribute : System.Attribute { }

        [System.AttributeUsage(System.AttributeTargets.Property)]
        public sealed class NotMappedAttribute : System.Attribute { }
        """;

    public static DiagnosticResult Diagnostic(string diagnosticId)
        => new(diagnosticId, DiagnosticSeverity.Error);

    public static Task VerifyAnalyzerAsync((string path, string source) mainSource, params DiagnosticResult[] expected)
        => VerifyAnalyzerAsync(DefaultAnalyzerConfig, [mainSource], expected);

    public static Task VerifyAnalyzerAsync((string path, string source) source1, (string path, string source) source2, params DiagnosticResult[] expected)
        => VerifyAnalyzerAsync(DefaultAnalyzerConfig, [source1, source2], expected);

    private static Task VerifyAnalyzerAsync(
        string analyzerConfig,
        (string path, string source)[] sources,
        DiagnosticResult[] expected)
    {
        var test = new CSharpAnalyzerTest<CodeAnalyzer, DefaultVerifier>
        {
            ReferenceAssemblies = ReferenceAssemblies.Net.Net90
        };

        foreach (var source in sources)
            test.TestState.Sources.Add(source);

        test.TestState.Sources.Add(("Config/Entities/Bases/EntityBase.cs", EntityBaseStub));
        test.TestState.Sources.Add(("Config/Database/Attributes/ColumnAttributes.cs", ColumnAttributeStubs));
        test.TestState.AdditionalFiles.Add(("analyzer-config.json", analyzerConfig));
        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }
}
