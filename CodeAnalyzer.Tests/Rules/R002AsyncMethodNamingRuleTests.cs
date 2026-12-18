using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = CSharpAnalyzerVerifier<AsyncMethodNamingRule, DefaultVerifier>;

public class AsyncMethodNamingRuleTests
{
    // ── Casos que deben reportar diagnóstico ───────────────────────────────────

    [Fact]
    public async Task Async_method_without_suffix_reports()
    {
        var code = """
            using System.Threading.Tasks;
            class C {
                public async Task {|#0:GetData|}() { await Task.Delay(1); }
            }
            """;

        var expected = Verifier.Diagnostic(RuleIds.R002)
            .WithLocation(0)
            .WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("GetData");

        await Verifier.VerifyAnalyzerAsync(code, expected);
    }

    [Fact]
    public async Task Task_return_without_async_keyword_reports()
    {
        var code = """
            using System.Threading.Tasks;
            class C {
                public Task {|#0:FetchUser|}() => Task.CompletedTask;
            }
            """;

        var expected = Verifier.Diagnostic(RuleIds.R002)
            .WithLocation(0)
            .WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("FetchUser");

        await Verifier.VerifyAnalyzerAsync(code, expected);
    }

    [Fact]
    public async Task Generic_Task_return_without_suffix_reports()
    {
        var code = """
            using System.Threading.Tasks;
            class C {
                public async Task<int> {|#0:Calculate|}() { return await Task.FromResult(1); }
            }
            """;

        var expected = Verifier.Diagnostic(RuleIds.R002)
            .WithLocation(0)
            .WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("Calculate");

        await Verifier.VerifyAnalyzerAsync(code, expected);
    }

    [Fact]
    public async Task ValueTask_without_suffix_reports()
    {
        var code = """
            using System.Threading.Tasks;
            class C {
                public async ValueTask {|#0:Save|}() { await Task.Delay(1); }
            }
            """;

        var expected = Verifier.Diagnostic(RuleIds.R002)
            .WithLocation(0)
            .WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("Save");

        await Verifier.VerifyAnalyzerAsync(code, expected);
    }

    // ── Casos que NO deben reportar diagnóstico ────────────────────────────────

    [Fact]
    public async Task Method_with_Async_suffix_is_clean()
    {
        var code = """
            using System.Threading.Tasks;
            class C {
                public async Task GetDataAsync() { await Task.Delay(1); }
                public Task FetchUserAsync() => Task.CompletedTask;
                public async Task<int> CalculateAsync() { return await Task.FromResult(1); }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Sync_method_is_clean()
    {
        var code = """
            class C {
                public void DoWork() { }
                public int GetValue() => 42;
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }

    [Fact]
    public async Task Override_of_external_method_without_suffix_is_exempt()
    {
        var code = """
            using System.Threading.Tasks;
            abstract class Base {
                public abstract Task {|#0:Process|}();
            }
            class Derived : Base {
                public override Task Process() => Task.CompletedTask;
            }
            """;

        // El override queda exento; solo se reporta la declaración base, que es código propio.
        var expected = Verifier.Diagnostic(RuleIds.R002)
            .WithLocation(0)
            .WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("Process");

        await Verifier.VerifyAnalyzerAsync(code, expected);
    }

    [Fact]
    public async Task Interface_implementation_without_suffix_is_exempt()
    {
        var code = """
            using System.Threading.Tasks;
            interface IService {
                Task {|#0:Execute|}();
            }
            class Service : IService {
                public Task Execute() => Task.CompletedTask;
            }
            """;

        // La implementación queda exenta; solo se reporta el miembro de la interfaz, que es código propio.
        var expected = Verifier.Diagnostic(RuleIds.R002)
            .WithLocation(0)
            .WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("Execute");

        await Verifier.VerifyAnalyzerAsync(code, expected);
    }

    [Fact]
    public async Task Main_entrypoint_is_exempt()
    {
        var code = """
            using System.Threading.Tasks;
            class Program {
                public static async Task Main(string[] args) { await Task.Delay(1); }
            }
            """;

        await Verifier.VerifyAnalyzerAsync(code);
    }
}