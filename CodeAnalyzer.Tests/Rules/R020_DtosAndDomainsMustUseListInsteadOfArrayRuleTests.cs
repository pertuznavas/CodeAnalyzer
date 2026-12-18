using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = CSharpAnalyzerVerifier<DtosAndDomainsMustUseListInsteadOfArrayRule, DefaultVerifier>;

public class DtosAndDomainsMustUseListInsteadOfArrayRuleTests
{
    [Fact]
    public async Task Dto_property_with_array_reports()
    {
        var code = """
            public class ClienteDto
            {
                public string{|#0:[]|} Nombres { get; set; } = System.Array.Empty<string>();
            }
            """;

        var test = new CSharpAnalyzerTest<DtosAndDomainsMustUseListInsteadOfArrayRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Modules/Clientes/DTOs/Responses/ClienteDto.cs", code));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R020)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("La propiedad 'Nombres' en DTOs o Domain no debe usar arrays. Debe usar List<T>."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Dto_field_with_array_reports()
    {
        var code = """
            public class ClienteDto
            {
                private int{|#0:[]|} _ids = System.Array.Empty<int>();
            }
            """;

        var test = new CSharpAnalyzerTest<DtosAndDomainsMustUseListInsteadOfArrayRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Modules/Clientes/DTOs/ClienteDto.cs", code));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R020)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("El campo '_ids' en DTOs o Domain no debe usar arrays. Debe usar List<T>."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Domain_property_with_array_reports()
    {
        var code = """
            public class ProyeccionDomain
            {
                public decimal{|#0:[]|} Valores { get; set; } = System.Array.Empty<decimal>();
            }
            """;

        var test = new CSharpAnalyzerTest<DtosAndDomainsMustUseListInsteadOfArrayRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Modules/Reportes/Domains/ProyeccionDomain.cs", code));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R020)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("La propiedad 'Valores' en DTOs o Domain no debe usar arrays. Debe usar List<T>."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Domain_field_with_array_reports()
    {
        var code = """
            public class ProyeccionDomain
            {
                private string{|#0:[]|} _columnas = System.Array.Empty<string>();
            }
            """;

        var test = new CSharpAnalyzerTest<DtosAndDomainsMustUseListInsteadOfArrayRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Modules/Reportes/Domains/ProyeccionDomain.cs", code));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R020)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("El campo '_columnas' en DTOs o Domain no debe usar arrays. Debe usar List<T>."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Dto_property_with_list_is_clean()
    {
        var code = """
            using System.Collections.Generic;

            public class ClienteDto
            {
                public List<string> Nombres { get; set; } = new();
            }
            """;

        var test = new CSharpAnalyzerTest<DtosAndDomainsMustUseListInsteadOfArrayRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Modules/Clientes/DTOs/Responses/ClienteDto.cs", code));

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Domain_property_with_list_is_clean()
    {
        var code = """
            using System.Collections.Generic;

            public class ProyeccionDomain
            {
                public List<decimal> Valores { get; set; } = new();
            }
            """;

        var test = new CSharpAnalyzerTest<DtosAndDomainsMustUseListInsteadOfArrayRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Modules/Reportes/Domains/ProyeccionDomain.cs", code));

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Entity_property_with_array_is_clean()
    {
        var code = """
            public class ClienteEntity
            {
                public string[] Nombres { get; set; } = System.Array.Empty<string>();
            }
            """;

        var test = new CSharpAnalyzerTest<DtosAndDomainsMustUseListInsteadOfArrayRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Modules/Clientes/Entities/ClienteEntity.cs", code));

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Service_property_with_array_is_clean()
    {
        var code = """
            public class ClienteService
            {
                public string[] Nombres { get; set; } = System.Array.Empty<string>();
            }
            """;

        var test = new CSharpAnalyzerTest<DtosAndDomainsMustUseListInsteadOfArrayRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Modules/Clientes/Services/ClienteService.cs", code));

        Assert.Empty(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Dto_property_with_jagged_array_reports()
    {
        var code = """
            public class ClienteDto
            {
                public string{|#0:[][]|} NombresAgrupados { get; set; } = System.Array.Empty<string[]>();
            }
            """;

        var test = new CSharpAnalyzerTest<DtosAndDomainsMustUseListInsteadOfArrayRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Modules/Clientes/DTOs/Requests/ClienteDto.cs", code));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R020)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("La propiedad 'NombresAgrupados' en DTOs o Domain no debe usar arrays. Debe usar List<T>."));

        Assert.Single(test.ExpectedDiagnostics);
        await test.RunAsync();
    }

    [Fact]
    public async Task Multiple_dto_array_members_report_each_one()
    {
        var code = """
            public class ClienteDto
            {
                public string{|#0:[]|} Nombres { get; set; } = System.Array.Empty<string>();
                public int{|#1:[]|} Ids { get; set; } = System.Array.Empty<int>();
            }
            """;

        var test = new CSharpAnalyzerTest<DtosAndDomainsMustUseListInsteadOfArrayRule, DefaultVerifier>
        {
            TestCode = code,
        };

        test.TestState.Sources.Clear();
        test.TestState.Sources.Add(("Modules/Clientes/DTOs/Responses/ClienteDto.cs", code));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R020)
                .WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("La propiedad 'Nombres' en DTOs o Domain no debe usar arrays. Debe usar List<T>."));

        test.ExpectedDiagnostics.Add(
            Verifier.Diagnostic(RuleIds.R020)
                .WithLocation(1)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("La propiedad 'Ids' en DTOs o Domain no debe usar arrays. Debe usar List<T>."));

        Assert.Equal(2, test.ExpectedDiagnostics.Count);
        await test.RunAsync();
    }
}