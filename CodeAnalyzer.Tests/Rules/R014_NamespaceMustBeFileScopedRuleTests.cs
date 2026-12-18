using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = CSharpAnalyzerVerifier<NamespaceMustBeFileScopedRule, DefaultVerifier>;

public class NamespaceMustBeFileScopedRuleTests
{
    [Fact]
    public async Task File_scoped_namespace_is_clean()
    {
        var code = """
            namespace Application.Services;

            public class ClienteService
            {
            }
            """;

        var test = new CSharpAnalyzerTest<NamespaceMustBeFileScopedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Block_scoped_namespace_reports()
    {
        var code = """
            namespace {|#0:Application.Services|}
            {
                public class ClienteService
                {
                }
            }
            """;

        var test = new CSharpAnalyzerTest<NamespaceMustBeFileScopedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R014)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Application.Services"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Multiple_block_scoped_namespaces_report_each_one()
    {
        var code = """
            namespace {|#0:Application.Services|}
            {
                public class ClienteService
                {
                }
            }

            namespace {|#1:Application.Repositories|}
            {
                public class ClienteRepository
                {
                }
            }
            """;

        var test = new CSharpAnalyzerTest<NamespaceMustBeFileScopedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R014)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Application.Services"));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R014)
                .WithLocation(1)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Application.Repositories"));

        Assert.Equal(2, test.ExpectedDiagnostics.Count);
        await test.RunAsync();
    }

    [Fact]
    public async Task No_namespace_is_clean()
    {
        var code = """
            public class ClienteService
            {
            }
            """;

        var test = new CSharpAnalyzerTest<NamespaceMustBeFileScopedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task File_scoped_namespace_with_usings_is_clean()
    {
        var code = """
            using System;

            namespace Application.Services;

            public class ClienteService
            {
                public DateTime Fecha { get; set; }
            }
            """;

        var test = new CSharpAnalyzerTest<NamespaceMustBeFileScopedRule, DefaultVerifier>
        {
            TestCode = code,
        };

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }
}