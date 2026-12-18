using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = CSharpAnalyzerVerifier<BlankLineBeforeReturnRule, DefaultVerifier>;

public class BlankLineBeforeReturnRuleTests
{
    [Fact]
    public async Task Return_as_first_statement_is_clean()
    {
        var code = """
            class C
            {
                public int GetValue()
                {
                    return 42;
                }
            }
            """;

        var test = new CSharpAnalyzerTest<BlankLineBeforeReturnRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Return_with_blank_line_before_is_clean()
    {
        var code = """
            class C
            {
                public int GetValue()
                {
                    var value = 42;

                    return value;
                }
            }
            """;

        var test = new CSharpAnalyzerTest<BlankLineBeforeReturnRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Return_without_blank_line_before_reports()
    {
        var code = """
            class C
            {
                public int GetValue()
                {
                    var value = 42;
                    {|#0:return|} value;
                }
            }
            """;

        var test = new CSharpAnalyzerTest<BlankLineBeforeReturnRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R022)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Multiple_statements_with_blank_line_before_return_is_clean()
    {
        var code = """
            class C
            {
                public int GetValue()
                {
                    var a = 1;
                    var b = 2;

                    return a + b;
                }
            }
            """;

        var test = new CSharpAnalyzerTest<BlankLineBeforeReturnRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Multiple_statements_without_blank_line_before_return_reports()
    {
        var code = """
            class C
            {
                public int GetValue()
                {
                    var a = 1;
                    var b = 2;
                    {|#0:return|} a + b;
                }
            }
            """;

        var test = new CSharpAnalyzerTest<BlankLineBeforeReturnRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R022)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Return_inside_if_block_with_blank_line_before_is_clean()
    {
        var code = """
            class C
            {
                public int GetValue(bool valid)
                {
                    if (valid)
                    {
                        var value = 42;

                        return value;
                    }

                    return 0;
                }
            }
            """;

        var test = new CSharpAnalyzerTest<BlankLineBeforeReturnRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Return_inside_if_block_without_blank_line_before_reports()
    {
        var code = """
            class C
            {
                public int GetValue(bool valid)
                {
                    if (valid)
                    {
                        var value = 42;
                        {|#0:return|} value;
                    }

                    return 0;
                }
            }
            """;

        var test = new CSharpAnalyzerTest<BlankLineBeforeReturnRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R022)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Return_after_comment_but_without_blank_line_reports()
    {
        var code = """
            class C
            {
                public int GetValue()
                {
                    var value = 42;
                    // comentario
                    {|#0:return|} value;
                }
            }
            """;

        var test = new CSharpAnalyzerTest<BlankLineBeforeReturnRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R022)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Return_after_blank_line_and_comment_is_clean()
    {
        var code = """
            class C
            {
                public int GetValue()
                {
                    var value = 42;

                    // comentario
                    return value;
                }
            }
            """;

        var test = new CSharpAnalyzerTest<BlankLineBeforeReturnRule, DefaultVerifier>
        {
            TestCode = code,
        };

        await test.RunAsync();
    }

    [Fact]
    public async Task Return_with_two_blank_lines_before_is_clean()
    {
        var code = """
            class C
            {
                public int GetValue()
                {
                    var value = 42;


                    return value;
                }
            }
            """;

        var test = new CSharpAnalyzerTest<BlankLineBeforeReturnRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }
}