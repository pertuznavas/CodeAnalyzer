using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = Microsoft.CodeAnalysis.CSharp.Testing.CSharpAnalyzerVerifier<BlankLineBeforeAttributeRule, DefaultVerifier>;

public class BlankLineBeforeAttributeRuleTests
{
    // ═══════════════════════════════════════════════════════════════════════════
    // Casos que deben reportar
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task Missing_blank_line_before_attribute_on_method_reports()
    {
        var code = """
            using System;
            class C {
                public void Foo() { }
                {|#0:[Obsolete]|}
                public void Bar() { }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R009).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Obsolete", "Bar"));
    }

    [Fact]
    public async Task Missing_blank_line_before_attribute_on_property_reports()
    {
        var code = """
            using System;
            class C {
                public int Foo { get; set; }
                {|#0:[Obsolete]|}
                public int Bar { get; set; }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R009).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Obsolete", "Bar"));
    }

    [Fact]
    public async Task Multiple_members_without_blank_lines_reports_each()
    {
        var code = """
            using System;
            class C {
                public void Foo() { }
                {|#0:[Obsolete]|}
                public void Bar() { }
                {|#1:[Obsolete]|}
                public void Baz() { }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R009).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Obsolete", "Bar"),
            Verifier.Diagnostic(RuleIds.R009).WithLocation(1)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Obsolete", "Baz"));
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Casos que NO deben reportar
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task Blank_line_before_attribute_is_clean()
    {
        var code = """
            using System;
            class C {
                public void Foo() { }

                [Obsolete]
                public void Bar() { }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task First_member_with_attribute_is_clean()
    {
        var code = """
            using System;
            class C {
                [Obsolete]
                public void Foo() { }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Stacked_attributes_are_clean()
    {
        var code = """
            using System;
            class C {
                public void Foo() { }

                [Obsolete]
                [CLSCompliant(true)]
                public void Bar() { }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Xml_doc_comment_above_attribute_is_clean()
    {
        var code = """
            using System;
            class C {
                public void Foo() { }

                /// <summary>Descripcion.</summary>
                [Obsolete]
                public void Bar() { }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Region_directive_above_attribute_is_clean()
    {
        var code = """
            using System;
            class C {
                public void Foo() { }

                #region Helpers
                [Obsolete]
                public void Bar() { }
                #endregion
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Endregion_directive_above_attribute_is_clean()
    {
        var code = """
            using System;
            class C {
                #region First
                public void Foo() { }
                #endregion
                [Obsolete]
                public void Bar() { }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Property_with_blank_line_before_attribute_is_clean()
    {
        var code = """
            using System;
            class C {
                public int Foo { get; set; }

                [Obsolete]
                public int Bar { get; set; }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }
}