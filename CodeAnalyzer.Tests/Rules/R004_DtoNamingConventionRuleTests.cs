using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = CSharpAnalyzerVerifier<DtoNamingConventionRule, DefaultVerifier>;

public class DtoNamingConventionRuleTests
{
    // ── Helpers para construir el test con ruta de archivo específica ──────────

    private static Task VerifyWithPath(string code, string filePath, params DiagnosticResult[] expected)
    {
        var test = new CSharpAnalyzerTest<DtoNamingConventionRule, DefaultVerifier>();
        test.TestState.Sources.Add((filePath, code));
        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }

    // ── Casos en Requests → sufijo "Request" ───────────────────────────────────

    [Fact]
    public async Task Class_in_Requests_without_suffix_reports()
    {
        var code = "class {|#0:CreateUser|}  { }";

        var expected = Verifier.Diagnostic(RuleIds.R004)
            .WithLocation(0).WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("CreateUser", "Requests", "Request");

        await VerifyWithPath(code,
            @"C:\repo\Modules\Usuarios\DTOs\Requests\CreateUser.cs",
            expected);
    }

    [Fact]
    public async Task Class_in_Requests_subdirectory_without_suffix_reports()
    {
        // Con subdirectorio entre DTOs y Requests
        var code = "class {|#0:UpdateUser|}  { }";

        var expected = Verifier.Diagnostic(RuleIds.R004)
            .WithLocation(0).WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("UpdateUser", "Requests", "Request");

        await VerifyWithPath(code,
            @"C:\repo\Modules\Usuarios\DTOs\Commands\Requests\UpdateUser.cs",
            expected);
    }

    [Fact]
    public async Task Class_in_Requests_with_correct_suffix_is_clean()
    {
        var code = "class CreateUserRequest { }";

        await VerifyWithPath(code,
            @"C:\repo\Modules\Usuarios\DTOs\Requests\CreateUserRequest.cs");
    }

    // ── Casos en Responses → sufijo "Response" ────────────────────────────────

    [Fact]
    public async Task Class_in_Responses_without_suffix_reports()
    {
        var code = "class {|#0:UserDetail|}  { }";

        var expected = Verifier.Diagnostic(RuleIds.R004)
            .WithLocation(0).WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("UserDetail", "Responses", "Response");

        await VerifyWithPath(code,
            @"C:\repo\Modules\Usuarios\DTOs\Responses\UserDetail.cs",
            expected);
    }

    [Fact]
    public async Task Class_in_Responses_subdirectory_without_suffix_reports()
    {
        var code = "class {|#0:UserSummary|}  { }";

        var expected = Verifier.Diagnostic(RuleIds.R004)
            .WithLocation(0).WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("UserSummary", "Responses", "Response");

        await VerifyWithPath(code,
            @"C:\repo\Modules\Usuarios\DTOs\Queries\Responses\UserSummary.cs",
            expected);
    }

    [Fact]
    public async Task Class_in_Responses_with_correct_suffix_is_clean()
    {
        var code = "class UserDetailResponse { }";

        await VerifyWithPath(code,
            @"C:\repo\Modules\Usuarios\DTOs\Responses\UserDetailResponse.cs");
    }

    // ── Casos en raíz DTOs → sufijo "Dto" ─────────────────────────────────────

    [Fact]
    public async Task Class_in_DTOs_root_without_suffix_reports()
    {
        var code = "class {|#0:UserAddress|}  { }";

        var expected = Verifier.Diagnostic(RuleIds.R004)
            .WithLocation(0).WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("UserAddress", "DTOs", "Dto");

        await VerifyWithPath(code,
            @"C:\repo\Modules\Usuarios\DTOs\UserAddress.cs",
            expected);
    }

    [Fact]
    public async Task Class_in_DTOs_root_with_correct_suffix_is_clean()
    {
        var code = "class UserAddressDto { }";

        await VerifyWithPath(code,
            @"C:\repo\Modules\Usuarios\DTOs\UserAddressDto.cs");
    }

    // ── Casos fuera de la estructura → no reportar ────────────────────────────

    [Fact]
    public async Task Class_outside_Modulos_is_clean()
    {
        var code = "class CreateUser { }";

        await VerifyWithPath(code,
            @"C:\repo\Services\CreateUser.cs");
    }

    [Fact]
    public async Task Class_in_Modulos_but_outside_DTOs_is_clean()
    {
        var code = "class UserService { }";

        await VerifyWithPath(code,
            @"C:\repo\Modules\Usuarios\Services\UserService.cs");
    }

    // ── Rutas Linux ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Linux_path_in_Requests_reports()
    {
        var code = "class {|#0:CreateProduct|}  { }";

        var expected = Verifier.Diagnostic(RuleIds.R004)
            .WithLocation(0).WithSeverity(DiagnosticSeverity.Warning)
            .WithArguments("CreateProduct", "Requests", "Request");

        await VerifyWithPath(code,
            "/home/dev/repo/Modules/Productos/DTOs/Requests/CreateProduct.cs",
            expected);
    }
}