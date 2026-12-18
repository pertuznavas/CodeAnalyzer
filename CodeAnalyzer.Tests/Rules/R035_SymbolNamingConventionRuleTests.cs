using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

public sealed class SymbolNamingConventionRuleTests
{
    [Fact]
    public async Task Invalid_namespace_types_and_members_should_report()
    {
        const string source = """
            namespace Company.{|CA035:requestDTO|};

            public class {|CA035:commentService|}
            {
                public readonly object {|CA035:_sharedCache|} = new();
                private readonly object {|CA035:requestDtoCache|} = new();
                private const int {|CA035:maxRetries|} = 3;

                public string {|CA035:requestDTO|} { get; set; } = string.Empty;

                public event System.EventHandler? {|CA035:saveRequested|};

                public void {|CA035:saveRequestDTO|}()
                {
                }
            }

            public interface {|CA035:IRequestDTOService|}
            {
            }

            public enum RequestStatus
            {
                {|CA035:pendingApproval|}
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task Invalid_locals_parameters_and_tuple_names_should_report()
    {
        const string source = """
            using System;

            public sealed class RequestService
            {
                public void Save(
                    string {|CA035:RequestDto|},
                    int requestCount)
                {
                    const int {|CA035:maxItems|} = 10;
                    var {|CA035:RequestDTO|} = 1;

                    foreach (var {|CA035:Item|} in new[] { 1, 2, 3 })
                    {
                    }

                    try
                    {
                    }
                    catch (Exception {|CA035:Ex|})
                    {
                    }

                    if (int.TryParse("1", out var {|CA035:RequestTotal|}))
                    {
                    }

                    (int {|CA035:requestId|}, string {|CA035:requestDTO|}) tupleType = default;
                    var tupleLiteral = ({|CA035:requestId|}: 1, {|CA035:requestDTO|}: "A");
                    var ({|CA035:LeftValue|}, {|CA035:RightDto|}) = (1, 2);

                    void {|CA035:buildRequestDTO|}() { }
                    buildRequestDTO();
                }
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task Primary_constructor_parameters_should_use_camel_case()
    {
        const string source = """
            public sealed class RequestController(string {|CA035:RequestDto|})
            {
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task Positional_record_parameters_should_use_pascal_case()
    {
        const string source = """
            public sealed record RequestDto(
                string {|CA035:requestDto|},
                int {|CA035:totalDTOCount|});
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }

    [Fact]
    public async Task Valid_symbols_should_not_report()
    {
        const string source = """
            using System;

            namespace Company.RequestDtos;

            public interface IRequestDtoService
            {
            }

            public sealed class RequestController(string requestDto)
            {
                public readonly object SharedCache = new();
                private readonly object _requestDtoCache = new();
                private const int MaxRetries = 3;

                public string RequestDto { get; } = requestDto;

                public event EventHandler? SaveRequested;

                public void SaveRequestDto(string requestDtoValue)
                {
                    const int MaxItems = 10;
                    var requestDtoCount = 1;

                    foreach (var item in new[] { 1, 2, 3 })
                    {
                    }

                    try
                    {
                    }
                    catch (Exception exception)
                    {
                    }

                    if (int.TryParse("1", out var requestTotal))
                    {
                    }

                    (int RequestId, string RequestDto) tupleType = default;
                    var tupleLiteral = (RequestId: 1, RequestDto: "A");
                    var (leftValue, rightDto) = (1, 2);

                    void BuildRequestDto() { }
                    BuildRequestDto();
                }
            }

            public sealed record ResponseDto(string RequestDto, int TotalDtoCount);

            public enum RequestStatus
            {
                PendingApproval
            }
            """;

        await AnalyzerVerifier.VerifyAnalyzerAsync(source);
    }
}

file static class AnalyzerVerifier
{
    private const string IsExternalInitStub = """
        namespace System.Runtime.CompilerServices;

        public static class IsExternalInit
        {
        }
        """;

    private const string AnalyzerConfig = """
        {
          "Rules": [
            {
              "RuleId": "CA035",
              "Severity": "Error",
              "Enabled": true
            }
          ]
        }
        """;

    public static Task VerifyAnalyzerAsync(string source)
    {
        var test = CreateTest(source, AnalyzerConfig);
        return test.RunAsync();
    }

    private static CSharpAnalyzerTest<SymbolNamingConventionRule, DefaultVerifier> CreateTest(string source, string analyzerConfig)
    {
        var test = new CSharpAnalyzerTest<SymbolNamingConventionRule, DefaultVerifier>
        {
            TestCode = source
        };

        test.TestState.Sources.Add(("Stubs/IsExternalInit.cs", IsExternalInitStub));
        test.TestState.AdditionalFiles.Add(("analyzer-config.json", analyzerConfig));
        test.SolutionTransforms.Add((solution, projectId) =>
        {
            var project = solution.GetProject(projectId)!;
            var parseOptions = ((CSharpParseOptions)project.ParseOptions!).WithLanguageVersion(LanguageVersion.Preview);
            return solution.WithProjectParseOptions(projectId, parseOptions);
        });
        return test;
    }
}
