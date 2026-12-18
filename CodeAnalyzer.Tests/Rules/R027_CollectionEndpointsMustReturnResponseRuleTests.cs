using CodeAnalyzer.Tests.Verifiers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

public sealed class CollectionEndpointsMustReturnResponseRuleTests
{
    [Fact]
    public async Task Should_report_endpoint_with_collection_in_signature()
    {
        const string controller = """
            using Microsoft.AspNetCore.Mvc;
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Modules.Users.Controllers;

            [ApiController]
            public class UsersController : ControllerBase
            {
                [HttpGet]
                public Task<ActionResult<List<int>>> GetUsers() => Task.FromResult(new ActionResult<List<int>>(new List<int>()));
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Controllers/UsersController.cs", controller),
            AnalyzerVerifier.Diagnostic(RuleIds.R027)
                .WithSpan("Controllers/UsersController.cs", 11, 42, 11, 50)
                .WithArguments("GetUsers"));
    }

    [Fact]
    public async Task Should_not_report_endpoint_with_response_wrapped_collection_in_signature()
    {
        const string controller = """
            using Microsoft.AspNetCore.Mvc;
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Modules.Users.Controllers;

            [ApiController]
            public class UsersController : ControllerBase
            {
                [HttpGet]
                public Task<ActionResult<Response<List<int>>>> GetUsers() => Task.FromResult(new ActionResult<Response<List<int>>>(new Response<List<int>>(new List<int>())));
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(("Controllers/UsersController.cs", controller));
    }

    [Fact]
    public async Task Should_report_i_action_result_endpoint_returning_ok_with_collection()
    {
        const string controller = """
            using Microsoft.AspNetCore.Mvc;
            using System.Collections.Generic;

            namespace Modules.Users.Controllers;

            [ApiController]
            public class UsersController : ControllerBase
            {
                [HttpGet]
                public IActionResult GetUsers()
                {
                    var users = new List<int>();
                    return Ok(users);
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("Controllers/UsersController.cs", controller),
            AnalyzerVerifier.Diagnostic(RuleIds.R027)
                .WithSpan("Controllers/UsersController.cs", 10, 26, 10, 34)
                .WithArguments("GetUsers"));
    }

    [Fact]
    public async Task Should_not_report_i_action_result_endpoint_returning_ok_with_response_wrapped_collection()
    {
        const string controller = """
            using Microsoft.AspNetCore.Mvc;
            using System.Collections.Generic;

            namespace Modules.Users.Controllers;

            [ApiController]
            public class UsersController : ControllerBase
            {
                [HttpGet]
                public IActionResult GetUsers()
                {
                    var response = new Response<List<int>>(new List<int>());
                    return Ok(response);
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(("Controllers/UsersController.cs", controller));
    }

    [Fact]
    public async Task Should_not_report_non_endpoint_method()
    {
        const string source = """
            using System.Collections.Generic;

            namespace Modules.Users.Services;

            public class UserService
            {
                public List<int> GetUsers() => new();
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(("Services/UserService.cs", source));
    }

    [Fact]
    public async Task Should_not_report_when_path_is_excluded()
    {
        const string controller = """
            using Microsoft.AspNetCore.Mvc;
            using System.Collections.Generic;
            using System.Threading.Tasks;

            namespace Modules.Users.Controllers;

            [ApiController]
            public class UsersController : ControllerBase
            {
                [HttpGet]
                public Task<ActionResult<List<int>>> GetUsers() => Task.FromResult(new ActionResult<List<int>>(new List<int>()));
            }
            """;

        const string config = """
            {
              "DefaultSeverity": "Warning",
              "Rules": [
                {
                  "RuleId": "CA027",
                  "Severity": "Error",
                  "Enabled": true,
                  "ExcludePaths": [ "LegacyControllers" ]
                },
                {
                  "RuleId": "CA001",
                  "Severity": "Error",
                  "Enabled": false
                },
                {
                  "RuleId": "CA002",
                  "Severity": "Warning",
                  "Enabled": false
                },
                {
                  "RuleId": "CA007",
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
                  "RuleId": "CA024",
                  "Severity": "Error",
                  "Enabled": false
                },
                {
                  "RuleId": "CA022",
                  "Severity": "Warning",
                  "Enabled": false
                },
                {
                  "RuleId": "CA023",
                  "Severity": "Warning",
                  "Enabled": false
                },
                {
                  "RuleId": "CA018",
                  "Severity": "Warning",
                  "Enabled": false
                }
              ]
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(
            ("LegacyControllers/UsersController.cs", controller),
            analyzerConfig: config);
    }
}

file static class AnalyzerVerifier
{
    private const string DefaultAnalyzerConfig = """
        {
          "DefaultSeverity": "Warning",
          "Rules": [
            {
              "RuleId": "CA027",
              "Severity": "Error",
              "Enabled": true
            },
            {
              "RuleId": "CA001",
              "Severity": "Error",
              "Enabled": false
            },
            {
              "RuleId": "CA002",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA007",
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
              "RuleId": "CA024",
              "Severity": "Error",
              "Enabled": false
            },
            {
              "RuleId": "CA022",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA023",
              "Severity": "Warning",
              "Enabled": false
            },
            {
              "RuleId": "CA018",
              "Severity": "Warning",
              "Enabled": false
            }
          ]
        }
        """;

    private const string AspNetMvcStubs = """
        namespace Microsoft.AspNetCore.Mvc;

        [System.AttributeUsage(System.AttributeTargets.Class)]
        public sealed class ApiControllerAttribute : System.Attribute { }

        [System.AttributeUsage(System.AttributeTargets.Method)]
        public sealed class HttpGetAttribute : System.Attribute { }

        [System.AttributeUsage(System.AttributeTargets.Method)]
        public sealed class HttpPostAttribute : System.Attribute { }

        [System.AttributeUsage(System.AttributeTargets.Method)]
        public sealed class HttpPutAttribute : System.Attribute { }

        [System.AttributeUsage(System.AttributeTargets.Method)]
        public sealed class HttpDeleteAttribute : System.Attribute { }

        [System.AttributeUsage(System.AttributeTargets.Method)]
        public sealed class HttpPatchAttribute : System.Attribute { }

        [System.AttributeUsage(System.AttributeTargets.Method)]
        public sealed class AcceptVerbsAttribute : System.Attribute { }

        public interface IActionResult { }

        public class ActionResult : IActionResult { }

        public class ActionResult<TValue> : ActionResult
        {
            public ActionResult(TValue value) { }
        }

        public abstract class ControllerBase
        {
            protected IActionResult Ok(object value) => new ActionResult();
            protected IActionResult Created(string uri, object value) => new ActionResult();
            protected IActionResult CreatedAtAction(string actionName, object routeValues, object value) => new ActionResult();
            protected IActionResult CreatedAtRoute(string routeName, object routeValues, object value) => new ActionResult();
            protected IActionResult Accepted(object value) => new ActionResult();
            protected IActionResult AcceptedAtAction(string actionName, object routeValues, object value) => new ActionResult();
            protected IActionResult AcceptedAtRoute(string routeName, object routeValues, object value) => new ActionResult();
            protected IActionResult Json(object value) => new ActionResult();
        }
        """;

    private const string ResponseStub = """
        public sealed class Response<TData>
        {
            public Response(TData data)
            {
                Data = data;
            }

            public TData Data { get; }
        }
        """;

    public static DiagnosticResult Diagnostic(string diagnosticId)
        => new(diagnosticId, DiagnosticSeverity.Error);

    public static Task VerifyAnalyzerAsync((string path, string source) mainSource, params DiagnosticResult[] expected)
        => VerifyAnalyzerAsync(mainSource, DefaultAnalyzerConfig, expected);

    public static Task VerifyAnalyzerAsync((string path, string source) mainSource, string analyzerConfig, params DiagnosticResult[] expected)
    {
        var test = new CSharpAnalyzerTest<CodeAnalyzer, DefaultVerifier>
        {
            ReferenceAssemblies = ReferenceAssemblies.Net.Net90
        };

        test.TestState.Sources.Add((mainSource.path, mainSource.source));
        test.TestState.Sources.Add(("Stubs/Microsoft.AspNetCore.Mvc.cs", AspNetMvcStubs));
        test.TestState.Sources.Add(("Shared/Response.cs", ResponseStub));
        test.TestState.AdditionalFiles.Add(("analyzer-config.json", analyzerConfig));
        test.DisabledDiagnostics.AddRange(RuleIsolation.OtherRuleIds(RuleIds.R027));
        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }
}
