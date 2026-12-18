using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = CSharpAnalyzerVerifier<BlankLineAfterBlockRule, DefaultVerifier>;

public class BlankLineAfterBlockRuleTests
{
    // ═══════════════════════════════════════════════════════════════════════════
    // Casos que deben reportar
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task Missing_blank_line_after_method_reports()
    {
        var code = """
            class C {
                void Foo() {
                    int x = 1;
                {|#0:}|}
                void Bar() { }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R008).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("}"));
    }

    [Fact]
    public async Task Missing_blank_line_after_if_reports()
    {
        var code = """
            class C {
                void Foo() {
                    if (true) {
                        int x = 1;
                    {|#0:}|}
                    int y = 2;
                }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R008).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("}"));
    }

    [Fact]
    public async Task Missing_blank_line_after_for_reports()
    {
        var code = """
            class C {
                void Foo() {
                    for (int i = 0; i < 10; i++) {
                        int x = i;
                    {|#0:}|}
                    int y = 2;
                }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R008).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("}"));
    }

    [Fact]
    public async Task Missing_blank_line_after_foreach_reports()
    {
        var code = """
            using System.Collections.Generic;
            class C {
                void Foo() {
                    foreach (var item in new List<int>()) {
                        int x = item;
                    {|#0:}|}
                    int y = 2;
                }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R008).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("}"));
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Casos que NO deben reportar
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task Blank_line_after_method_is_clean()
    {
        var code = """
            class C {
                void Foo() {
                    int x = 1;
                }

                void Bar() { }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Blank_line_after_if_is_clean()
    {
        var code = """
            class C {
                void Foo() {
                    if (true) {
                        int x = 1;
                    }

                    int y = 2;
                }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Closing_brace_followed_by_closing_brace_is_clean()
    {
        var code = """
            class C {
                void Foo() {
                    int x = 1;
                }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Else_after_if_block_is_clean()
    {
        var code = """
            class C {
                void Foo() {
                    if (true) {
                        int x = 1;
                    } else {
                        int y = 2;
                    }
                }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Catch_after_try_block_is_clean()
    {
        var code = """
            class C {
                void Foo() {
                    try {
                        int x = 1;
                    } catch {
                        int y = 2;
                    } finally {
                        int z = 3;
                    }
                }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Do_while_semicolon_is_clean()
    {
        var code = """
            class C {
                void Foo() {
                    int i = 0;
                    do {
                        i++;
                    } while (i < 10);

                    int y = i;
                }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Last_brace_in_file_is_clean()
    {
        var code = """
            class C {
                void Foo() {
                    int x = 1;
                }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }
}