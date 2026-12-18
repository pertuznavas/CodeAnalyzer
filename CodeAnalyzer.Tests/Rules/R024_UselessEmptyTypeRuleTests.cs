using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

public sealed class UselessEmptyTypeRuleTests
{
    [Fact]
    public async Task Should_report_empty_class_without_base_list()
    {
        var code = """
            public class [|Customer|]
            {
            }
            """;

        await AnalyzerVerifier<UselessEmptyTypeRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_report_empty_interface_without_base_list()
    {
        var code = """
            public interface [|ICustomerRepository|]
            {
            }
            """;

        await AnalyzerVerifier<UselessEmptyTypeRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_report_empty_struct_without_base_list()
    {
        var code = """
            public struct [|Money|]
            {
            }
            """;

        await AnalyzerVerifier<UselessEmptyTypeRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_report_empty_record_without_parameters_members_or_base_list()
    {
        var code = """
            public record [|ProjectionMarker|]
            {
            }
            """;

        await AnalyzerVerifier<UselessEmptyTypeRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_report_empty_record_struct_without_parameters_members_or_base_list()
    {
        var code = """
            public record struct [|ProjectionMarker|]
            {
            }
            """;

        await AnalyzerVerifier<UselessEmptyTypeRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_not_report_empty_interface_with_base_list()
    {
        var code = """
            public interface IFoo { void Execute(); }
            public interface IBar { void Rollback(); }

            public interface ICustomerRepository : IFoo, IBar
            {
            }
            """;

        await AnalyzerVerifier<UselessEmptyTypeRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_not_report_empty_class_with_base_type()
    {
        var code = """
            public class BaseType
            {
                public int Id { get; set; }
            }

            public class CustomerRepository : BaseType
            {
            }
            """;

        await AnalyzerVerifier<UselessEmptyTypeRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_not_report_empty_class_that_inherits_base_type()
    {
        var code = """
            public class SaldosCuentasActivosBase
            {
                public decimal Total { get; set; }
            }

            public class SaldosCuentasActivos : SaldosCuentasActivosBase
            {
            }
            """;

        await AnalyzerVerifier<UselessEmptyTypeRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_not_report_empty_interface_that_extends_other_interfaces()
    {
        var code = """
            public interface IFoo
            {
                void Execute();
            }

            public interface IBar : IFoo
            {
            }
            """;

        await AnalyzerVerifier<UselessEmptyTypeRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_not_report_positional_record()
    {
        var code = """
            public record MonthRange(int Start, int End);
            """;

        await AnalyzerVerifier<UselessEmptyTypeRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_not_report_positional_record_with_complex_types()
    {
        var code = """
            using System;

            public record DateRange(DateTimeOffset Start, DateTimeOffset End);
            """;

        await AnalyzerVerifier<UselessEmptyTypeRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_not_report_positional_record_struct()
    {
        var code = """
            public record struct MonthRange(int Start, int End);
            """;

        await AnalyzerVerifier<UselessEmptyTypeRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_not_report_empty_record_with_base_list()
    {
        var code = """
            public interface IMarker { void Mark() { } }

            public record ProjectionMarker : IMarker
            {
            }
            """;

        await AnalyzerVerifier<UselessEmptyTypeRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_not_report_non_empty_class()
    {
        var code = """
            public class Customer
            {
                public int Id { get; set; }
            }
            """;

        await AnalyzerVerifier<UselessEmptyTypeRule>.VerifyAnalyzerAsync(code);
    }
}

file static class AnalyzerVerifier<TAnalyzer>
    where TAnalyzer : Microsoft.CodeAnalysis.Diagnostics.DiagnosticAnalyzer, new()
{
    public static Task VerifyAnalyzerAsync(string source)
    {
        var test = new CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>
        {
            TestCode = source,
            ReferenceAssemblies = ReferenceAssemblies.Net.Net90
        };

        return test.RunAsync();
    }
}
