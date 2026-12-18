using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = CSharpAnalyzerVerifier<ModuleStructureRule, DefaultVerifier>;

public class ModuleStructureRuleTests
{
    private const string Empty = "class Placeholder { }";
    private const string DefaultAnalyzerConfig = """
        {
          "Enabled": true,
          "DefaultSeverity": "Warning",
          "Rules": [
            {
              "RuleId": "CA007",
              "Severity": "Warning",
              "Enabled": true
            }
          ]
        }
        """;

    private static Task VerifyWithFiles(
        IEnumerable<(string filePath, string code)> files,
        params DiagnosticResult[] expected)
        => VerifyWithFiles(files, DefaultAnalyzerConfig, expected);

    private static Task VerifyWithFiles(
        IEnumerable<(string filePath, string code)> files,
        string analyzerConfig,
        params DiagnosticResult[] expected)
    {
        var test = new CSharpAnalyzerTest<ModuleStructureRule, DefaultVerifier>();
        var fileIndex = 0;
        foreach (var (filePath, code) in files)
        {
            fileIndex++;
            test.TestState.Sources.Add((filePath, MakeSourceUnique(code, fileIndex)));
        }

        test.TestState.AdditionalFiles.Add(("analyzer-config.json", analyzerConfig));
        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }

    private static string MakeSourceUnique(string code, int fileIndex) =>
        code.Replace("Placeholder", $"Placeholder{fileIndex}", StringComparison.Ordinal);

    [Fact]
    public async Task Required_structure_without_optional_folders_is_clean()
    {
        var files = new[]
        {
            (@"C:\repo\Modules\CarterasActivas\Contracts\ICarteraContract.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Controllers\CarteraController.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Dtos\Requests\CreateRequest.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Dtos\Responses\CarteraResponse.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Entities\CarteraEntity.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Mappers\CarteraMapper.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Repositories\CarteraRepository.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Services\CarteraService.cs", Empty),
        };

        await VerifyWithFiles(files);
    }

    [Fact]
    public async Task Optional_folders_present_with_correct_names_is_clean()
    {
        var files = new[]
        {
            (@"C:\repo\Modules\CarterasActivas\Contracts\ICarteraContract.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Controllers\CarteraController.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Dtos\Requests\CreateRequest.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Dtos\Responses\CarteraResponse.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Entities\CarteraEntity.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Mappers\CarteraMapper.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Repositories\CarteraRepository.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Services\CarteraService.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Domains\CarteraDomain.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Enums\CarteraEnum.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Utils\Configs\ModuleConfig.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Utils\Constants\ModuleConstants.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Utils\Mocks\ModuleMock.cs", Empty),
        };

        await VerifyWithFiles(files);
    }

    [Fact]
    public async Task Missing_required_root_folder_reports()
    {
        var files = new[]
        {
            (@"C:\repo\Modules\CarterasActivas\Controllers\CarteraController.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Dtos\Requests\CreateRequest.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Dtos\Responses\CarteraResponse.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Entities\CarteraEntity.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Mappers\CarteraMapper.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Repositories\CarteraRepository.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Services\CarteraService.cs", Empty),
        };

        await VerifyWithFiles(files,
            Verifier.Diagnostic(RuleIds.R007).WithSeverity(DiagnosticSeverity.Warning)
                .WithSpan(@"C:\repo\Modules\CarterasActivas\Controllers\CarteraController.cs", 1, 1, 1, 23)
                .WithArguments("CarterasActivas", "falta la carpeta obligatoria 'Contracts'."));
    }

    [Fact]
    public async Task Missing_dtos_subfolders_is_clean_when_no_root_request_or_response_exists()
    {
        var files = new[]
        {
            (@"C:\repo\Modules\CarterasActivas\Contracts\ICarteraContract.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Controllers\CarteraController.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Dtos\SharedDto.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Entities\CarteraEntity.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Mappers\CarteraMapper.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Repositories\CarteraRepository.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Services\CarteraService.cs", Empty),
        };

        await VerifyWithFiles(files);
    }

    [Fact]
    public async Task Root_request_dto_requires_requests_folder()
    {
        var files = new[]
        {
            (@"C:\repo\Modules\CarterasActivas\Contracts\ICarteraContract.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Controllers\CarteraController.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Dtos\CarteraRequest.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Entities\CarteraEntity.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Mappers\CarteraMapper.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Repositories\CarteraRepository.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Services\CarteraService.cs", Empty),
        };

        await VerifyWithFiles(files,
            Verifier.Diagnostic(RuleIds.R007).WithSeverity(DiagnosticSeverity.Warning)
                .WithSpan(@"C:\repo\Modules\CarterasActivas\Dtos\CarteraRequest.cs", 1, 1, 1, 23)
                .WithArguments("CarterasActivas", "falta la carpeta obligatoria 'Dtos/Requests' porque existen DTOs directos en 'Dtos' con sufijo 'Request'."));
    }

    [Fact]
    public async Task Root_response_dto_requires_responses_folder()
    {
        var files = new[]
        {
            (@"C:\repo\Modules\CarterasActivas\Contracts\ICarteraContract.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Controllers\CarteraController.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Dtos\CarteraResponse.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Entities\CarteraEntity.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Mappers\CarteraMapper.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Repositories\CarteraRepository.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Services\CarteraService.cs", Empty),
        };

        await VerifyWithFiles(files,
            Verifier.Diagnostic(RuleIds.R007).WithSeverity(DiagnosticSeverity.Warning)
                .WithSpan(@"C:\repo\Modules\CarterasActivas\Dtos\CarteraResponse.cs", 1, 1, 1, 23)
                .WithArguments("CarterasActivas", "falta la carpeta obligatoria 'Dtos/Responses' porque existen DTOs directos en 'Dtos' con sufijo 'Response'."));
    }

    [Fact]
    public async Task Singular_root_folder_reports_rename_without_missing_plural()
    {
        var files = new[]
        {
            (@"C:\repo\Modules\CarterasActivas\Contract\ICarteraContract.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Controllers\CarteraController.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Dtos\Requests\CreateRequest.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Dtos\Responses\CarteraResponse.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Entities\CarteraEntity.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Mappers\CarteraMapper.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Repositories\CarteraRepository.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Services\CarteraService.cs", Empty),
        };

        await VerifyWithFiles(files,
            Verifier.Diagnostic(RuleIds.R007).WithSeverity(DiagnosticSeverity.Warning)
                .WithSpan(@"C:\repo\Modules\CarterasActivas\Contract\ICarteraContract.cs", 1, 1, 1, 23)
                .WithArguments("CarterasActivas", "la carpeta 'Contract' debe llamarse 'Contracts'."));
    }

    [Fact]
    public async Task Dtos_folder_must_be_named_dtos_and_not_dtos_uppercase()
    {
        var files = new[]
        {
            (@"C:\repo\Modules\CarterasActivas\Contracts\ICarteraContract.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Controllers\CarteraController.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\DTOs\Requests\CreateRequest.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\DTOs\Responses\CarteraResponse.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Entities\CarteraEntity.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Mappers\CarteraMapper.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Repositories\CarteraRepository.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Services\CarteraService.cs", Empty),
        };

        await VerifyWithFiles(files,
            Verifier.Diagnostic(RuleIds.R007).WithSeverity(DiagnosticSeverity.Warning)
                .WithSpan(@"C:\repo\Modules\CarterasActivas\DTOs\Requests\CreateRequest.cs", 1, 1, 1, 23)
                .WithArguments("CarterasActivas", "la carpeta 'DTOs' debe llamarse 'Dtos'."));
    }

    [Fact]
    public async Task Optional_domain_folder_in_singular_reports_rename()
    {
        var files = new[]
        {
            (@"C:\repo\Modules\CarterasActivas\Contracts\ICarteraContract.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Controllers\CarteraController.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Dtos\Requests\CreateRequest.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Dtos\Responses\CarteraResponse.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Domain\CarteraDomain.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Entities\CarteraEntity.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Mappers\CarteraMapper.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Repositories\CarteraRepository.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Services\CarteraService.cs", Empty),
        };

        await VerifyWithFiles(files,
            Verifier.Diagnostic(RuleIds.R007).WithSeverity(DiagnosticSeverity.Warning)
                .WithSpan(@"C:\repo\Modules\CarterasActivas\Domain\CarteraDomain.cs", 1, 1, 1, 23)
                .WithArguments("CarterasActivas", "la carpeta 'Domain' debe llamarse 'Domains'."));
    }

    [Fact]
    public async Task Utils_subfolder_outside_utils_reports_relocation()
    {
        var files = new[]
        {
            (@"C:\repo\Modules\CarterasActivas\Contracts\ICarteraContract.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Controllers\CarteraController.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Dtos\Requests\CreateRequest.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Dtos\Responses\CarteraResponse.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Entities\CarteraEntity.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Mappers\CarteraMapper.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Repositories\CarteraRepository.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Services\CarteraService.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Configs\ModuleConfig.cs", Empty),
        };

        await VerifyWithFiles(files,
            Verifier.Diagnostic(RuleIds.R007).WithSeverity(DiagnosticSeverity.Warning)
                .WithSpan(@"C:\repo\Modules\CarterasActivas\Configs\ModuleConfig.cs", 1, 1, 1, 23)
                .WithArguments("CarterasActivas", "la carpeta 'Configs' debe ubicarse como 'Utils/Configs'."));
    }

    [Fact]
    public async Task Singular_utils_subfolder_inside_utils_reports_rename()
    {
        var files = new[]
        {
            (@"C:\repo\Modules\CarterasActivas\Contracts\ICarteraContract.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Controllers\CarteraController.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Dtos\Requests\CreateRequest.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Dtos\Responses\CarteraResponse.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Entities\CarteraEntity.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Mappers\CarteraMapper.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Repositories\CarteraRepository.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Services\CarteraService.cs", Empty),
            (@"C:\repo\Modules\CarterasActivas\Utils\Config\ModuleConfig.cs", Empty),
        };

        await VerifyWithFiles(files,
            Verifier.Diagnostic(RuleIds.R007).WithSeverity(DiagnosticSeverity.Warning)
                .WithSpan(@"C:\repo\Modules\CarterasActivas\Utils\Config\ModuleConfig.cs", 1, 1, 1, 23)
                .WithArguments("CarterasActivas", "la carpeta 'Utils/Config' debe llamarse 'Utils/Configs'."));
    }

    [Fact]
    public async Task Singular_wrong_root_folder_reports_even_if_plural_exists()
    {
        var files = new[]
        {
            (@"C:\repo\Modules\Users\Contract\ILegacyContract.cs", Empty),
            (@"C:\repo\Modules\Users\Contracts\IUsersContract.cs", Empty),
            (@"C:\repo\Modules\Users\Controllers\UsersController.cs", Empty),
            (@"C:\repo\Modules\Users\Dtos\Requests\CreateRequest.cs", Empty),
            (@"C:\repo\Modules\Users\Dtos\Responses\UsersResponse.cs", Empty),
            (@"C:\repo\Modules\Users\Entities\UserEntity.cs", Empty),
            (@"C:\repo\Modules\Users\Mappers\UserMapper.cs", Empty),
            (@"C:\repo\Modules\Users\Repositories\UserRepository.cs", Empty),
            (@"C:\repo\Modules\Users\Services\UserService.cs", Empty),
        };

        await VerifyWithFiles(files,
            Verifier.Diagnostic(RuleIds.R007).WithSeverity(DiagnosticSeverity.Warning)
                .WithSpan(@"C:\repo\Modules\Users\Contract\ILegacyContract.cs", 1, 1, 1, 23)
                .WithArguments("Users", "la carpeta 'Contract' debe llamarse 'Contracts'."));
    }

    [Fact]
    public async Task Files_outside_modules_are_ignored()
    {
        var files = new[]
        {
            (@"C:\repo\Config\AppConfig.cs", Empty),
            (@"C:\repo\Properties\AssemblyInfo.cs", Empty),
        };

        await VerifyWithFiles(files);
    }

    [Fact]
    public async Task Rule_should_not_report_when_module_is_outside_global_scope()
    {
        var files = new[]
        {
            (@"C:\repo\Modules\Users\Controllers\UsersController.cs", Empty),
            (@"C:\repo\Modules\Users\Dtos\Requests\CreateRequest.cs", Empty),
            (@"C:\repo\Modules\Users\Dtos\Responses\UsersResponse.cs", Empty),
            (@"C:\repo\Modules\Users\Entities\UserEntity.cs", Empty),
            (@"C:\repo\Modules\Users\Mappers\UserMapper.cs", Empty),
            (@"C:\repo\Modules\Users\Repositories\UserRepository.cs", Empty),
            (@"C:\repo\Modules\Users\Services\UserService.cs", Empty),
        };

        const string analyzerConfig = """
            {
              "Enabled": true,
              "DefaultSeverity": "Warning",
              "IncludePaths": [ "Modules/CarteraActiva", "Modules/AuditLog" ],
              "Rules": [
                {
                  "RuleId": "CA007",
                  "Severity": "Warning",
                  "Enabled": true
                }
              ]
            }
            """;

        await VerifyWithFiles(files, analyzerConfig);
    }
}
