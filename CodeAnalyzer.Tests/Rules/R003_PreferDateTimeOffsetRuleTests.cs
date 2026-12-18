using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = global::CodeAnalyzer.Tests.Verifiers.AnalyzerVerifier<PreferDateTimeOffsetRule>;

public class PreferDateTimeOffsetRuleTests
{
    // ── Casos que deben reportar diagnóstico ───────────────────────────────────

    [Fact]
    public async Task DateTime_local_variable_reports()
    {
        var code = """
            using System;
            class C {
                void M() { {|#0:DateTime|} d = DateTime.Now; }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R003).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning).WithArguments("DateTime"));
    }

    [Fact]
    public async Task DateTime_parameter_reports()
    {
        var code = """
            using System;
            class C {
                void M({|#0:DateTime|} date) { }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R003).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning).WithArguments("DateTime"));
    }

    [Fact]
    public async Task DateTime_return_type_reports()
    {
        var code = """
            using System;
            class C {
                {|#0:DateTime|} GetDate() => DateTime.Now;
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R003).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning).WithArguments("DateTime"));
    }

    [Fact]
    public async Task DateTime_property_reports()
    {
        var code = """
            using System;
            class C {
                public {|#0:DateTime|} CreatedAt { get; set; }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R003).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning).WithArguments("DateTime"));
    }

    [Fact]
    public async Task DateTime_field_reports()
    {
        var code = """
            using System;
            class C {
                private {|#0:DateTime|} _date;
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R003).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning).WithArguments("DateTime"));
    }

    [Fact]
    public async Task DateOnly_reports()
    {
        var code = """
            using System;
            class C {
                void M({|#0:DateOnly|} date) { }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R003).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning).WithArguments("DateOnly"));
    }

    [Fact]
    public async Task DateTime_generic_argument_reports()
    {
        var code = """
            using System;
            using System.Collections.Generic;
            class C {
                List<{|#0:DateTime|}> GetDates() => new();
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R003).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning).WithArguments("DateTime"));
    }

    [Fact]
    public async Task DateTime_object_creation_reports()
    {
        var code = """
            using System;
            class C {
                void M() { var d = new {|#0:DateTime|}(2024, 1, 1); }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R003).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning).WithArguments("DateTime"));
    }

    [Fact]
    public async Task DateTime_object_creation_without_var_reports()
    {
        var code = """
            using System;
            class C {
                object M() => new {|#0:DateTime|}(2024, 1, 1);
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R003).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning).WithArguments("DateTime"));
    }

    [Fact]
    public async Task Var_inferred_as_DateTime_reports()
    {
        var code = """
            using System;
            class C {
                void M() { {|#0:var|} d = DateTime.Now; }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code,
            Verifier.Diagnostic(RuleIds.R003).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning).WithArguments("DateTime"));
    }

    // ── Casos que NO deben reportar diagnóstico ────────────────────────────────

    [Fact]
    public async Task DateTimeOffset_is_clean()
    {
        var code = """
            using System;
            class C {
                public DateTimeOffset CreatedAt { get; set; }
                DateTimeOffset GetDate() => DateTimeOffset.Now;
                void M(DateTimeOffset dto) { var d = new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero); }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task TimeSpan_and_TimeOnly_are_clean()
    {
        var code = """
            using System;
            class C {
                void M(TimeSpan ts, TimeOnly t) { }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }
}