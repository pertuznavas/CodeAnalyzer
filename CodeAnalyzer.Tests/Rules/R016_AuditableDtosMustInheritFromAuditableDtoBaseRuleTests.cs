using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = CSharpAnalyzerVerifier<AuditableDtosMustInheritFromAuditableDtoBaseRule, DefaultVerifier>;

public class AuditableDtosMustInheritFromAuditableDtoBaseRuleTests
{
    [Fact]
    public async Task Dto_inside_requests_with_id_createdat_updatedat_and_dto_base_reports()
    {
        var dtoBase = """
            namespace Backend.Config.Entities.Bases
            {
                public abstract class DtoBase
                {
                }
            }
            """;

        var code = """
            using System;
            using Backend.Config.Entities.Bases;

            public class {|#0:ClienteRequest|} : DtoBase
            {
                public long Id { get; set; }
                public DateTimeOffset CreatedAt { get; set; }
                public DateTimeOffset UpdatedAt { get; set; }
            }
            """;

        var test = new CSharpAnalyzerTest<AuditableDtosMustInheritFromAuditableDtoBaseRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Config/Entities/Bases/DtoBase.cs", dtoBase));
        test.TestState.Sources.Add(("Modules/Clientes/DTOs/Requests/ClienteRequest.cs", code));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R016)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("ClienteRequest"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Dto_inside_responses_with_id_createdat_updatedat_and_dto_base_reports()
    {
        var dtoBase = """
            namespace Backend.Config.Entities.Bases
            {
                public abstract class DtoBase
                {
                }
            }
            """;

        var code = """
            using System;
            using Backend.Config.Entities.Bases;

            public class {|#0:ClienteResponse|} : DtoBase
            {
                public Guid Id { get; set; }
                public DateTimeOffset CreatedAt { get; set; }
                public DateTimeOffset UpdatedAt { get; set; }
            }
            """;

        var test = new CSharpAnalyzerTest<AuditableDtosMustInheritFromAuditableDtoBaseRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Config/Entities/Bases/DtoBase.cs", dtoBase));
        test.TestState.Sources.Add(("Modules/Clientes/DTOs/Responses/ClienteResponse.cs", code));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R016)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("ClienteResponse"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Shared_dto_inside_dtos_root_with_id_createdat_updatedat_and_dto_base_reports()
    {
        var dtoBase = """
            namespace Backend.Config.Entities.Bases
            {
                public abstract class DtoBase
                {
                }
            }
            """;

        var code = """
            using System;
            using Backend.Config.Entities.Bases;

            public class {|#0:PeriodoDto|} : DtoBase
            {
                public string Id { get; set; } = string.Empty;
                public DateTimeOffset CreatedAt { get; set; }
                public DateTimeOffset UpdatedAt { get; set; }
            }
            """;

        var test = new CSharpAnalyzerTest<AuditableDtosMustInheritFromAuditableDtoBaseRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Config/Entities/Bases/DtoBase.cs", dtoBase));
        test.TestState.Sources.Add(("Modules/Clientes/DTOs/PeriodoDto.cs", code));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R016)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("PeriodoDto"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Dto_inside_Dtos_with_id_createdat_updatedat_and_dto_base_reports()
    {
        var dtoBase = """
            namespace Backend.Config.Entities.Bases
            {
                public abstract class DtoBase
                {
                }
            }
            """;

        var code = """
            using System;
            using Backend.Config.Entities.Bases;

            public class {|#0:ClienteRequest|} : DtoBase
            {
                public long Id { get; set; }
                public DateTimeOffset CreatedAt { get; set; }
                public DateTimeOffset UpdatedAt { get; set; }
            }
            """;

        var test = new CSharpAnalyzerTest<AuditableDtosMustInheritFromAuditableDtoBaseRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Config/Entities/Bases/DtoBase.cs", dtoBase));
        test.TestState.Sources.Add(("Modules/Clientes/Dtos/Requests/ClienteRequest.cs", code));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R016)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("ClienteRequest"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Dto_inheriting_auditable_dto_base_is_clean()
    {
        var dtoBase = """
            namespace Backend.Config.Entities.Bases
            {
                public abstract class DtoBase
                {
                }
            }
            """;

        var auditableDtoBase = """
            using System;

            namespace Backend.Config.Entities.Bases
            {
                public abstract class AuditableDtoBase<TId> : DtoBase
                {
                    public TId Id { get; set; }
                    public DateTimeOffset CreatedAt { get; set; }
                    public DateTimeOffset UpdatedAt { get; set; }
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

        var test = new CSharpAnalyzerTest<AuditableDtosMustInheritFromAuditableDtoBaseRule, DefaultVerifier>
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
    public async Task Dto_inheriting_generic_auditable_dto_base_is_clean()
    {
        var dtoBase = """
            namespace Backend.Config.Entities.Bases
            {
                public abstract class DtoBase
                {
                }
            }
            """;

        var auditableDtoBase = """
            using System;

            namespace Backend.Config.Entities.Bases
            {
                public abstract class AuditableDtoBase<TId> : DtoBase
                {
                    public TId Id { get; set; }
                    public DateTimeOffset CreatedAt { get; set; }
                    public DateTimeOffset UpdatedAt { get; set; }
                }

                public abstract class AuditableDtoBase : AuditableDtoBase<long>
                {
                }
            }
            """;

        var code = """
            using System;
            using Backend.Config.Entities.Bases;

            public class ClienteResponse : AuditableDtoBase<Guid>
            {
                public string Nombre { get; set; } = string.Empty;
            }
            """;

        var test = new CSharpAnalyzerTest<AuditableDtosMustInheritFromAuditableDtoBaseRule, DefaultVerifier>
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
    public async Task Dto_with_only_id_and_dates_missing_one_member_is_clean()
    {
        var dtoBase = """
            namespace Backend.Config.Entities.Bases
            {
                public abstract class DtoBase
                {
                }
            }
            """;

        var code = """
            using System;
            using Backend.Config.Entities.Bases;

            public class ClienteRequest : DtoBase
            {
                public long Id { get; set; }
                public DateTimeOffset CreatedAt { get; set; }
            }
            """;

        var test = new CSharpAnalyzerTest<AuditableDtosMustInheritFromAuditableDtoBaseRule, DefaultVerifier>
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
    public async Task Class_outside_dtos_with_id_createdat_updatedat_is_clean()
    {
        var dtoBase = """
            namespace Backend.Config.Entities.Bases
            {
                public abstract class DtoBase
                {
                }
            }
            """;

        var code = """
            using System;
            using Backend.Config.Entities.Bases;

            public class ClienteService : DtoBase
            {
                public long Id { get; set; }
                public DateTimeOffset CreatedAt { get; set; }
                public DateTimeOffset UpdatedAt { get; set; }
            }
            """;

        var test = new CSharpAnalyzerTest<AuditableDtosMustInheritFromAuditableDtoBaseRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Config/Entities/Bases/DtoBase.cs", dtoBase));
        test.TestState.Sources.Add(("Modules/Clientes/Services/ClienteService.cs", code));

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Dto_without_base_with_auditable_members_reports()
    {
        var code = """
            using System;

            public class {|#0:ClienteRequest|}
            {
                public long Id { get; set; }
                public DateTimeOffset CreatedAt { get; set; }
                public DateTimeOffset UpdatedAt { get; set; }
            }
            """;

        var test = new CSharpAnalyzerTest<AuditableDtosMustInheritFromAuditableDtoBaseRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Modules/Clientes/DTOs/Requests/ClienteRequest.cs", code));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R016)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("ClienteRequest"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Dto_with_non_dto_direct_base_is_clean()
    {
        var code = """
            using System;

            public abstract class BaseClienteDto
            {
            }

            public class ClienteRequest : BaseClienteDto
            {
                public long Id { get; set; }
                public DateTimeOffset CreatedAt { get; set; }
                public DateTimeOffset UpdatedAt { get; set; }
            }
            """;

        var test = new CSharpAnalyzerTest<AuditableDtosMustInheritFromAuditableDtoBaseRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Modules/Clientes/Dtos/Requests/ClienteRequest.cs", code));

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Derived_dto_without_declaring_members_is_clean_but_base_dto_reports()
    {
        var dtoBase = """
            namespace Backend.Config.Entities.Bases
            {
                public abstract class DtoBase
                {
                }
            }
            """;

        var baseDto = """
            using System;
            using Backend.Config.Entities.Bases;

            public abstract class BaseClienteDto : DtoBase
            {
                public long Id { get; set; }
                public DateTimeOffset CreatedAt { get; set; }
                public DateTimeOffset UpdatedAt { get; set; }
            }
            """;

        var code = """
            public class ClienteResponse : BaseClienteDto
            {
                public string Nombre { get; set; } = string.Empty;
            }
            """;

        var test = new CSharpAnalyzerTest<AuditableDtosMustInheritFromAuditableDtoBaseRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Config/Entities/Bases/DtoBase.cs", dtoBase));
        test.TestState.Sources.Add(("Modules/Clientes/DTOs/BaseClienteDto.cs", baseDto));
        test.TestState.Sources.Add(("Modules/Clientes/DTOs/Responses/ClienteResponse.cs", code));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R016)
                .WithSpan("Modules/Clientes/DTOs/BaseClienteDto.cs", 4, 23, 4, 37)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("BaseClienteDto"));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }
}
