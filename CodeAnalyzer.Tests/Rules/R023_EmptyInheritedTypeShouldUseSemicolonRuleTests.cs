using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

public sealed class EmptyInheritedTypeShouldUseSemicolonRuleTests
{
    [Fact]
    public async Task Should_report_empty_interface_with_base_list_and_braces()
    {
        var code = """
            public interface IFoo { }
            public interface IBar { }

            public interface [|IBonoAmortizacionRepository|] : IFoo, IBar
            {
            }
            """;

        await AnalyzerVerifier<EmptyInheritedTypeShouldUseSemicolonRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_report_empty_class_with_base_type_and_braces()
    {
        var code = """
            public class BaseType { }

            public class [|CustomerRepository|] : BaseType
            {
            }
            """;

        await AnalyzerVerifier<EmptyInheritedTypeShouldUseSemicolonRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_report_empty_class_with_interface_and_braces()
    {
        var code = """
            public interface ICustomerRepository { }

            public class [|CustomerRepository|] : ICustomerRepository
            {
            }
            """;

        await AnalyzerVerifier<EmptyInheritedTypeShouldUseSemicolonRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_report_empty_struct_with_interface_and_braces()
    {
        var code = """
            public interface IMarker { }

            public struct [|Money|] : IMarker
            {
            }
            """;

        await AnalyzerVerifier<EmptyInheritedTypeShouldUseSemicolonRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_report_empty_record_with_base_list_and_braces()
    {
        var code = """
            public interface IMarker { }

            public record [|ProjectionMarker|] : IMarker
            {
            }
            """;

        await AnalyzerVerifier<EmptyInheritedTypeShouldUseSemicolonRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_report_empty_record_struct_with_base_list_and_braces()
    {
        var code = """
            public interface IMarker { }

            public record struct [|ProjectionMarker|] : IMarker
            {
            }
            """;

        await AnalyzerVerifier<EmptyInheritedTypeShouldUseSemicolonRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_not_report_empty_interface_declared_with_semicolon()
    {
        var code = """
            public interface IFoo { }
            public interface IBar { }

            public interface IBonoAmortizacionRepository : IFoo, IBar;
            """;

        await AnalyzerVerifier<EmptyInheritedTypeShouldUseSemicolonRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_not_report_empty_class_without_base_list()
    {
        var code = """
            public class Customer
            {
            }
            """;

        await AnalyzerVerifier<EmptyInheritedTypeShouldUseSemicolonRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_not_report_non_empty_type_with_base_list()
    {
        var code = """
            public interface IFoo { }

            public class CustomerRepository : IFoo
            {
                public int Id { get; set; }
            }
            """;

        await AnalyzerVerifier<EmptyInheritedTypeShouldUseSemicolonRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_not_report_positional_record()
    {
        var code = """
            public record MonthRange(int Start, int End);
            """;

        await AnalyzerVerifier<EmptyInheritedTypeShouldUseSemicolonRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_not_report_empty_class_with_base_type_declared_with_semicolon()
    {
        var code = """
            public class BaseType { }

            public class CustomerRepository : BaseType;
            """;

        await AnalyzerVerifier<EmptyInheritedTypeShouldUseSemicolonRule>.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Should_not_report_empty_record_struct_declared_with_semicolon()
    {
        var code = """
            public interface IMarker { }

            public record struct ProjectionMarker : IMarker;
            """;

        await AnalyzerVerifier<EmptyInheritedTypeShouldUseSemicolonRule>.VerifyAnalyzerAsync(code);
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
