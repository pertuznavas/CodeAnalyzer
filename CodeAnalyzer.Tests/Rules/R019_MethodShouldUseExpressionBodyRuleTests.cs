using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = CSharpAnalyzerVerifier<MethodShouldUseExpressionBodyRule, DefaultVerifier>;

public class MethodShouldUseExpressionBodyRuleTests
{
    [Fact]
    public async Task Method_with_single_return_statement_reports()
    {
        var code = """
            class C
            {
                public int {|#0:GetValue|}()
                {
                    return 42;
                }
            }
            """;

        var expected = Verifier.Diagnostic(RuleIds.R019)
            .WithLocation(0)
            .WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("GetValue");

        await Verifier.VerifyAnalyzerAsync(code, expected);
    }

    [Fact]
    public async Task Void_method_with_single_expression_statement_reports()
    {
        var code = """
            using System;

            class C
            {
                public void {|#0:Log|}()
                {
                    Console.WriteLine("ok");
                }
            }
            """;

        var expected = Verifier.Diagnostic(RuleIds.R019)
            .WithLocation(0)
            .WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("Log");

        await Verifier.VerifyAnalyzerAsync(code, expected);
    }

    [Fact]
    public async Task Async_method_with_single_await_expression_statement_reports()
    {
        var code = """
            using System.Threading.Tasks;

            class C
            {
                public async Task {|#0:SaveAsync|}()
                {
                    await Task.Delay(1);
                }
            }
            """;

        var expected = Verifier.Diagnostic(RuleIds.R019)
            .WithLocation(0)
            .WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("SaveAsync");

        await Verifier.VerifyAnalyzerAsync(code, expected);
    }

    [Fact]
    public async Task Method_with_single_throw_statement_reports()
    {
        var code = """
            using System;

            class C
            {
                public string {|#0:GetName|}()
                {
                    throw new NotImplementedException();
                }
            }
            """;

        var expected = Verifier.Diagnostic(RuleIds.R019)
            .WithLocation(0)
            .WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("GetName");

        await Verifier.VerifyAnalyzerAsync(code, expected);
    }

    [Fact]
    public async Task Local_function_with_single_return_statement_reports()
    {
        var code = """
            class C
            {
                public int Execute()
                {
                    int {|#0:GetValue|}()
                    {
                        return 42;
                    }

                    return GetValue();
                }
            }
            """;

        var expected = Verifier.Diagnostic(RuleIds.R019)
            .WithLocation(0)
            .WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("GetValue");

        await Verifier.VerifyAnalyzerAsync(code, expected);
    }

    [Fact]
    public async Task Expression_bodied_method_is_clean()
    {
        var code = """
            class C
            {
                public int GetValue() => 42;
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Method_with_multiple_statements_is_clean()
    {
        var code = """
            class C
            {
                public int GetValue()
                {
                    var x = 40;
                    return x + 2;
                }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Method_with_single_local_declaration_is_clean()
    {
        var code = """
            class C
            {
                public void Initialize()
                {
                    var x = 42;
                }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Abstract_method_is_clean()
    {
        var code = """
            abstract class C
            {
                public abstract int GetValue();
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Partial_method_is_clean()
    {
        var code = """
            partial class C
            {
                partial void OnChanged();
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Interface_method_is_clean()
    {
        var code = """
            interface ICalculator
            {
                int GetValue();
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }
}