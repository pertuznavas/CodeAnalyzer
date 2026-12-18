using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = CSharpAnalyzerVerifier<MethodSignatureMustStartOnSingleLineRule, DefaultVerifier>;

public class MethodSignatureMustStartOnSingleLineRuleTests
{
    [Fact]
    public async Task Method_with_full_signature_on_single_line_is_clean()
    {
        var code = """
            class C
            {
                public async System.Threading.Tasks.Task<int> GetValueAsync()
                {
                    return 1;
                }
            }
            """;

        var test = new CSharpAnalyzerTest<MethodSignatureMustStartOnSingleLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Method_with_modifier_split_from_return_type_reports()
    {
        var code = """
            class C
            {
                public async
                System.Threading.Tasks.Task<int> {|#0:GetValueAsync|}()
                {
                    return 1;
                }
            }
            """;

        var test = new CSharpAnalyzerTest<MethodSignatureMustStartOnSingleLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R021)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("GetValueAsync"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Method_with_return_type_split_from_name_reports()
    {
        var code = """
            class C
            {
                public async System.Threading.Tasks.Task<int>
                {|#0:GetValueAsync|}()
                {
                    return 1;
                }
            }
            """;

        var test = new CSharpAnalyzerTest<MethodSignatureMustStartOnSingleLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R021)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("GetValueAsync"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Method_with_first_modifier_split_from_rest_reports()
    {
        var code = """
            class C
            {
                public
                async System.Threading.Tasks.Task<int> {|#0:GetValueAsync|}()
                {
                    return 1;
                }
            }
            """;

        var test = new CSharpAnalyzerTest<MethodSignatureMustStartOnSingleLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R021)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("GetValueAsync"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Private_static_void_method_on_single_line_is_clean()
    {
        var code = """
            class C
            {
                private static void Execute()
                {
                }
            }
            """;

        var test = new CSharpAnalyzerTest<MethodSignatureMustStartOnSingleLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Private_static_void_method_split_reports()
    {
        var code = """
            class C
            {
                private static
                void {|#0:Execute|}()
                {
                }
            }
            """;

        var test = new CSharpAnalyzerTest<MethodSignatureMustStartOnSingleLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R021)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Execute"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Method_without_modifiers_with_return_type_and_name_on_same_line_is_clean()
    {
        var code = """
            class C
            {
                int GetValue()
                {
                    return 42;
                }
            }
            """;

        var test = new CSharpAnalyzerTest<MethodSignatureMustStartOnSingleLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Method_without_modifiers_with_return_type_and_name_on_different_lines_reports()
    {
        var code = """
            class C
            {
                int
                {|#0:GetValue|}()
                {
                    return 42;
                }
            }
            """;

        var test = new CSharpAnalyzerTest<MethodSignatureMustStartOnSingleLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R021)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("GetValue"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Local_function_with_full_signature_on_single_line_is_clean()
    {
        var code = """
            class C
            {
                public int Execute()
                {
                    static int GetValue()
                    {
                        return 42;
                    }

                    return GetValue();
                }
            }
            """;

        var test = new CSharpAnalyzerTest<MethodSignatureMustStartOnSingleLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Local_function_with_split_signature_reports()
    {
        var code = """
            class C
            {
                public int Execute()
                {
                    static int
                    {|#0:GetValue|}()
                    {
                        return 42;
                    }

                    return GetValue();
                }
            }
            """;

        var test = new CSharpAnalyzerTest<MethodSignatureMustStartOnSingleLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R021)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("GetValue"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Interface_method_with_return_type_and_name_on_same_line_is_clean()
    {
        var code = """
            interface ICalculator
            {
                int GetValue();
            }
            """;

        var test = new CSharpAnalyzerTest<MethodSignatureMustStartOnSingleLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Interface_method_with_return_type_and_name_on_different_lines_reports()
    {
        var code = """
            interface ICalculator
            {
                int
                {|#0:GetValue|}();
            }
            """;

        var test = new CSharpAnalyzerTest<MethodSignatureMustStartOnSingleLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R021)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("GetValue"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }
}