using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = CSharpAnalyzerVerifier<FileMustEndWithBlankLineRule, DefaultVerifier>;

public class FileMustEndWithBlankLineRuleTests
{
    [Fact]
    public async Task File_with_blank_line_at_end_is_clean()
    {
        var code = "public class ClienteService\r\n{\r\n}\r\n\r\n";

        var test = new CSharpAnalyzerTest<FileMustEndWithBlankLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task File_without_final_newline_reports()
    {
        var code = "public class ClienteService\r\n{\r\n}";

        var test = new CSharpAnalyzerTest<FileMustEndWithBlankLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R015)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithSpan(3, 1, 3, 2)
                .WithArguments("El archivo debe terminar con un salto de línea final."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task File_with_final_newline_but_without_blank_line_reports()
    {
        var code = "public class ClienteService\r\n{\r\n}\r\n";

        var test = new CSharpAnalyzerTest<FileMustEndWithBlankLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R015)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithSpan(3, 1, 3, 2)
                .WithArguments("El archivo debe terminar con una línea en blanco final."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task File_with_spaces_on_last_line_reports_specific_message()
    {
        var code = "public class ClienteService\r\n{\r\n}\r\n   ";

        var test = new CSharpAnalyzerTest<FileMustEndWithBlankLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R015)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithSpan(4, 1, 4, 4)
                .WithArguments("La última línea del archivo debe estar en blanco real; no debe contener espacios ni tabs."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task File_with_tabs_on_last_line_reports_specific_message()
    {
        var code = "public class ClienteService\r\n{\r\n}\r\n\t\t";

        var test = new CSharpAnalyzerTest<FileMustEndWithBlankLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R015)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithSpan(4, 1, 4, 3)
                .WithArguments("La última línea del archivo debe estar en blanco real; no debe contener espacios ni tabs."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task File_with_mixed_spaces_and_tabs_on_last_line_reports_specific_message()
    {
        var code = "public class ClienteService\r\n{\r\n}\r\n \t ";

        var test = new CSharpAnalyzerTest<FileMustEndWithBlankLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R015)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithSpan(4, 1, 4, 4)
                .WithArguments("La última línea del archivo debe estar en blanco real; no debe contener espacios ni tabs."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Empty_file_is_clean()
    {
        var code = string.Empty;

        var test = new CSharpAnalyzerTest<FileMustEndWithBlankLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task File_with_unix_newlines_and_blank_line_at_end_is_clean()
    {
        var code = "public class ClienteService\n{\n}\n\n";

        var test = new CSharpAnalyzerTest<FileMustEndWithBlankLineRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }
}