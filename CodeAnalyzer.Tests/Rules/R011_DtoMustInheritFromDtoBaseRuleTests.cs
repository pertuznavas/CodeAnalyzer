using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = CSharpAnalyzerVerifier<DtoMustInheritFromDtoBaseRule, DefaultVerifier>;

public class DtoMustInheritFromDtoBaseRuleTests
{
    [Fact]
    public async Task Dto_inside_DTOs_without_base_reports()
    {
        var code = """
            public class {|#0:ClienteRequest|}
            {
                public string Nombre { get; set; } = string.Empty;
            }
            """;

        var test = new CSharpAnalyzerTest<DtoMustInheritFromDtoBaseRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Modules/Clientes/DTOs/Requests/ClienteRequest.cs", code));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R011)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("ClienteRequest"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Dto_inside_nested_DTOs_without_base_reports()
    {
        var code = """
            public class {|#0:ResumenDto|}
            {
                public int Total { get; set; }
            }
            """;

        var test = new CSharpAnalyzerTest<DtoMustInheritFromDtoBaseRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Modules/Reportes/DTOs/Responses/Internos/ResumenDto.cs", code));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R011)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("ResumenDto"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Dto_inside_Dtos_without_base_reports()
    {
        var code = """
            public class {|#0:ClienteRequest|}
            {
                public string Nombre { get; set; } = string.Empty;
            }
            """;

        var test = new CSharpAnalyzerTest<DtoMustInheritFromDtoBaseRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Modules/Clientes/Dtos/Requests/ClienteRequest.cs", code));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R011)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("ClienteRequest"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Dto_inheriting_directly_from_DtoBase_is_clean()
    {
        var dtoBase = """
            namespace Backend.Config.Entities.Bases
            {
                public abstract class DtoBase { }
            }
            """;

        var code = """
            using Backend.Config.Entities.Bases;

            public class ClienteRequest : DtoBase
            {
                public string Nombre { get; set; } = string.Empty;
            }
            """;

        var test = new CSharpAnalyzerTest<DtoMustInheritFromDtoBaseRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Config/Entities/Bases/DtoBase.cs", dtoBase));
        test.TestState.Sources.Add(("Modules/Clientes/DTOs/Requests/ClienteRequest.cs", code));

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Dto_inside_Dtos_inheriting_directly_from_DtoBase_is_clean()
    {
        var dtoBase = """
            namespace Backend.Config.Entities.Bases
            {
                public abstract class DtoBase { }
            }
            """;

        var code = """
            using Backend.Config.Entities.Bases;

            public class ClienteRequest : DtoBase
            {
                public string Nombre { get; set; } = string.Empty;
            }
            """;

        var test = new CSharpAnalyzerTest<DtoMustInheritFromDtoBaseRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Config/Entities/Bases/DtoBase.cs", dtoBase));
        test.TestState.Sources.Add(("Modules/Clientes/Dtos/Requests/ClienteRequest.cs", code));

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Dto_inheriting_indirectly_from_AuditableDtoBase_is_clean()
    {
        var dtoBase = """
            namespace Backend.Config.Entities.Bases
            {
                public abstract class DtoBase { }
            }
            """;

        var auditableDtoBase = """
            namespace Backend.Config.Entities.Bases
            {
                public abstract class AuditableDtoBase<TId> : DtoBase
                {
                    public TId? Id { get; set; }
                }

                public abstract class AuditableDtoBase : AuditableDtoBase<long>
                {
                }
            }
            """;

        var code = """
            using Backend.Config.Entities.Bases;

            public class ClienteResponse : AuditableDtoBase
            {
                public string Nombre { get; set; } = string.Empty;
            }
            """;

        var test = new CSharpAnalyzerTest<DtoMustInheritFromDtoBaseRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Config/Entities/Bases/DtoBase.cs", dtoBase));
        test.TestState.Sources.Add(("Config/Entities/Bases/AuditableDtoBase.cs", auditableDtoBase));
        test.TestState.Sources.Add(("Modules/Clientes/DTOs/Responses/ClienteResponse.cs", code));

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Abstract_class_inside_DTOs_without_base_reports()
    {
        var code = """
            public abstract class {|#0:BaseClienteDto|}
            {
            }
            """;

        var test = new CSharpAnalyzerTest<DtoMustInheritFromDtoBaseRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Modules/Clientes/DTOs/BaseClienteDto.cs", code));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R011)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("BaseClienteDto"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Class_outside_DTOs_without_base_is_clean()
    {
        var code = """
            public class ClienteService
            {
            }
            """;

        var test = new CSharpAnalyzerTest<DtoMustInheritFromDtoBaseRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Modules/Clientes/Services/ClienteService.cs", code));

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Class_inside_DTOs_inheriting_other_DtoBase_with_same_name_reports()
    {
        var fakeDtoBase = """
            namespace Another.Namespace
            {
                public abstract class DtoBase { }
            }
            """;

        var realDtoBase = """
            namespace Backend.Config.Entities.Bases
            {
                public abstract class DtoBase { }
            }
            """;

        var code = """
            using Another.Namespace;

            public class {|#0:ClienteRequest|} : DtoBase
            {
                public string Nombre { get; set; } = string.Empty;
            }
            """;

        var test = new CSharpAnalyzerTest<DtoMustInheritFromDtoBaseRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Another/Namespace/DtoBase.cs", fakeDtoBase));
        test.TestState.Sources.Add(("Config/Entities/Bases/DtoBase.cs", realDtoBase));
        test.TestState.Sources.Add(("Modules/Clientes/DTOs/Requests/ClienteRequest.cs", code));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R011)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("ClienteRequest"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }
}
