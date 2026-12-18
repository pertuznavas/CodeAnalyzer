using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

public sealed class AuthAttributeMustUseCentralizedPermissionsRuleTests
{
    [Fact]
    public async Task Should_report_endpoint_without_auth_in_action_or_controller()
    {
        const string code = """
            using Microsoft.AspNetCore.Mvc;

            public class UsersController : ControllerBase
            {
                [HttpGet]
                public void {|#0:Get|}() { }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            code,
            "Controllers/UsersController.cs",
            AnalyzerVerifier.Diagnostic(RuleIds.R029)
                .WithLocation(0)
                .WithArguments(string.Format(AnalyzerVerifier.MissingAuthMessage, "Get")));
    }

    [Fact]
    public async Task Should_not_report_endpoint_when_controller_has_auth()
    {
        const string code = """
            using Microsoft.AspNetCore.Mvc;

            [Auth(Backend.Config.Entities.Permissions.UsersRead)]
            public class UsersController : ControllerBase
            {
                [HttpGet]
                public void Get() { }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(code, "Controllers/UsersController.cs");
    }

    [Fact]
    public async Task Should_not_report_endpoint_when_action_has_auth()
    {
        const string code = """
            using Microsoft.AspNetCore.Mvc;

            public class UsersController : ControllerBase
            {
                [HttpGet]
                [Auth(Backend.Config.Entities.Permissions.UsersRead)]
                public void Get() { }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(code, "Controllers/UsersController.cs");
    }

    [Fact]
    public async Task Should_report_authorize_attribute_at_class_level()
    {
        const string code = """
            [{|#0:Authorize|}]
            public class UsersController
            {
                public void Get() { }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            code,
            "Controllers/UsersController.cs",
            AnalyzerVerifier.Diagnostic(RuleIds.R029)
                .WithLocation(0)
                .WithArguments(AnalyzerVerifier.ReplaceAuthorizeMessage));
    }

    [Fact]
    public async Task Should_report_authorize_attribute_at_method_level()
    {
        const string code = """
            public class UsersController
            {
                [{|#0:Authorize|}]
                public void Get() { }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            code,
            "Controllers/UsersController.cs",
            AnalyzerVerifier.Diagnostic(RuleIds.R029)
                .WithLocation(0)
                .WithArguments(AnalyzerVerifier.ReplaceAuthorizeMessage));
    }

    [Fact]
    public async Task Should_report_auth_attribute_with_literal_string()
    {
        const string code = """
            public class UsersController
            {
                [Auth({|#0:"Users.Read"|})]
                public void Get() { }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            code,
            "Controllers/UsersController.cs",
            AnalyzerVerifier.Diagnostic(RuleIds.R029)
                .WithLocation(0)
                .WithArguments(AnalyzerVerifier.CentralizedPermissionsMessage));
    }

    [Fact]
    public async Task Should_report_auth_attribute_with_external_constant()
    {
        const string code = """
            public class UsersController
            {
                [Auth({|#0:Backend.Config.Entities.LegacyPermissions.UsersRead|})]
                public void Get() { }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            code,
            "Controllers/UsersController.cs",
            AnalyzerVerifier.Diagnostic(RuleIds.R029)
                .WithLocation(0)
                .WithArguments(AnalyzerVerifier.CentralizedPermissionsMessage));
    }

    [Fact]
    public async Task Should_not_report_auth_attribute_with_entities_permissions_constant()
    {
        const string code = """
            public class UsersController
            {
                [Auth(Backend.Config.Entities.Permissions.UsersRead)]
                public void Get() { }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(code, "Controllers/UsersController.cs");
    }

    [Fact]
    public async Task Should_not_report_auth_attribute_with_static_imported_entities_permissions_constant()
    {
        const string code = """
            using static Backend.Config.Entities.Permissions;

            public class UsersController
            {
                [Auth(UsersRead)]
                public void Get() { }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(code, "Controllers/UsersController.cs");
    }

    [Fact]
    public async Task Should_not_report_when_path_is_excluded()
    {
        const string code = """
            [Authorize]
            public class GeneratedController
            {
                public void Get() { }
            }
            """;

        const string config = """
            {
              "DefaultSeverity": "Warning",
              "Rules": [
                {
                  "RuleId": "CA029",
                  "Severity": "Error",
                  "Enabled": true,
                  "ExcludePaths": [ "Generated" ]
                },
                {
                  "RuleId": "CA008",
                  "Severity": "Warning",
                  "Enabled": false
                },
                {
                  "RuleId": "CA012",
                  "Severity": "Warning",
                  "Enabled": false
                },
                {
                  "RuleId": "CA015",
                  "Severity": "Warning",
                  "Enabled": false
                },
                {
                  "RuleId": "CA023",
                  "Severity": "Warning",
                  "Enabled": false
                },
                {
                  "RuleId": "CA024",
                  "Severity": "Error",
                  "Enabled": false
                },
                {
                  "RuleId": "CA026",
                  "Severity": "Error",
                  "Enabled": false
                }
              ]
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(code, "Generated/GeneratedController.cs", config);
    }
}

file static class AnalyzerVerifier
{
    public const string ReplaceAuthorizeMessage = "Use [Auth] en lugar de [Authorize] en la clase o acción.";
    public const string MissingAuthMessage = "El endpoint '{0}' debe declarar [Auth] en la acción o en la clase controladora.";
    public const string CentralizedPermissionsMessage =
        "El atributo [Auth] debe usar constantes de 'Backend.Config.Entities.Permissions' en lugar de strings directos o constantes externas.";

    private const string DefaultAnalyzerConfig = """
        {
          "DefaultSeverity": "Warning",
          "Rules": [
            {
              "RuleId": "CA029",
              "Severity": "Error",
              "Enabled": true
            },
            {
              "RuleId": "CA001",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA003",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA008",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA012",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA015",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA018",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA023",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA024",
              "Severity": "Error",
              "Enabled": false
            },
            {
              "RuleId": "CA026",
              "Severity": "Error",
              "Enabled": false
            }
          ]
        }
        """;

    private const string AuthorizeAttributeStub = """
        [System.AttributeUsage(System.AttributeTargets.Class | System.AttributeTargets.Method, AllowMultiple = true)]
        public sealed class AuthorizeAttribute : System.Attribute
        {
            public AuthorizeAttribute() { }
            public AuthorizeAttribute(string permission) { }
        }
        """;

    private const string AuthAttributeStub = """
        [System.AttributeUsage(System.AttributeTargets.Class | System.AttributeTargets.Method, AllowMultiple = true)]
        public sealed class AuthAttribute : System.Attribute
        {
            public AuthAttribute(params string[] permissions) { }
        }
        """;

    private const string PermissionsStub = """
        namespace Backend.Config.Entities;

        public static class Permissions
        {
            public const string UsersRead = "Users.Read";
            public const string UsersWrite = "Users.Write";
        }
        """;

    private const string LegacyPermissionsStub = """
        namespace Backend.Config.Entities;

        public static class LegacyPermissions
        {
            public const string UsersRead = "Users.Read";
        }
        """;

    private const string AspNetMvcStubs = """
        namespace Microsoft.AspNetCore.Mvc;

        [System.AttributeUsage(System.AttributeTargets.Method)]
        public sealed class HttpGetAttribute : System.Attribute { }

        public abstract class ControllerBase { }
        """;

    public static DiagnosticResult Diagnostic(string diagnosticId)
        => new(diagnosticId, DiagnosticSeverity.Error);

    public static Task VerifyAnalyzerAsync(string source, string filePath, params DiagnosticResult[] expected)
        => VerifyAnalyzerAsync(source, filePath, DefaultAnalyzerConfig, expected);

    public static Task VerifyAnalyzerAsync(string source, string filePath, string analyzerConfig, params DiagnosticResult[] expected)
    {
        var test = new CSharpAnalyzerTest<CodeAnalyzer, DefaultVerifier>
        {
            ReferenceAssemblies = ReferenceAssemblies.Net.Net90
        };

        test.TestState.Sources.Add((filePath, source));
        test.TestState.Sources.Add(("Config/Security/AuthorizeAttribute.cs", AuthorizeAttributeStub));
        test.TestState.Sources.Add(("Config/Security/AuthAttribute.cs", AuthAttributeStub));
        test.TestState.Sources.Add(("Config/Entities/Permissions.cs", PermissionsStub));
        test.TestState.Sources.Add(("Config/Entities/LegacyPermissions.cs", LegacyPermissionsStub));
        test.TestState.Sources.Add(("Stubs/Microsoft.AspNetCore.Mvc.cs", AspNetMvcStubs));
        test.TestState.AdditionalFiles.Add(("analyzer-config.json", analyzerConfig));
        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }
}
