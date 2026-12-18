using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerVerifier<NoMultipleBlankLinesRule, DefaultVerifier>;

public class NoMultipleBlankLinesRuleTests
{
    [Fact]
    public async Task Two_consecutive_blank_lines_reports()
    {
        var code = "class C {\n\n\n    void Foo() { }\n}";
        // Línea 0: class C {
        // Línea 1: (en blanco)  ← se reporta aquí
        // Línea 2: (en blanco)
        // Línea 3:     void Foo() { }
        // Línea 4: }

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R010)
                .WithSpan(2, 1, 2, 1)
                .WithSeverity(DiagnosticSeverity.Warning));
    }

    [Fact]
    public async Task Three_consecutive_blank_lines_reports_once()
    {
        var code = "class C {\n\n\n\n    void Foo() { }\n}";

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R010)
                .WithSpan(2, 1, 2, 1)
                .WithSeverity(DiagnosticSeverity.Warning));
    }

    [Fact]
    public async Task Single_blank_line_is_clean()
    {
        var code = """
            class C {

                void Foo() { }

                void Bar() { }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task No_blank_lines_is_clean()
    {
        var code = """
            class C {
                void Foo() { }
                void Bar() { }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Two_separate_blank_line_blocks_reports_each()
    {
        var code = "class C {\n\n\n    void Foo() { }\n\n\n    void Bar() { }\n}";

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R010)
                .WithSpan(2, 1, 2, 1)
                .WithSeverity(DiagnosticSeverity.Warning),
            Verifier.Diagnostic(RuleIds.R010)
                .WithSpan(5, 1, 5, 1)
                .WithSeverity(DiagnosticSeverity.Warning));
    }
}