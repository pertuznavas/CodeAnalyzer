using CodeAnalyzer.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalyzer.Tests.Rules;

using Verifier = CSharpAnalyzerVerifier<CollectionTypeConventionRule, DefaultVerifier>;

public class CollectionTypeConventionRuleTests
{
    // ── Helper ─────────────────────────────────────────────────────────────────

    private static Task VerifyWithPath(string code, string filePath, params DiagnosticResult[] expected)
    {
        var test = new CSharpAnalyzerTest<CollectionTypeConventionRule, DefaultVerifier>();
        test.TestState.Sources.Add((filePath, code));
        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Capa DTOs → se debe usar List<T>
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task ICollection_in_Dto_reports()
    {
        var code = """
            using System.Collections.Generic;
            class OrderRequest {
                public {|#0:ICollection<string>|} Items { get; set; }
            }
            """;

        await VerifyWithPath(code,
            @"C:\repo\Modules\Pedidos\DTOs\Requests\OrderRequest.cs",
            Verifier.Diagnostic(RuleIds.R006).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("DTOs", "List<T>", "ICollection"));
    }

    [Fact]
    public async Task IEnumerable_in_Dto_reports()
    {
        var code = """
            using System.Collections.Generic;
            class OrderResponse {
                public {|#0:IEnumerable<string>|} Tags { get; set; }
            }
            """;

        await VerifyWithPath(code,
            @"C:\repo\Modules\Pedidos\DTOs\Responses\OrderResponse.cs",
            Verifier.Diagnostic(RuleIds.R006).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("DTOs", "List<T>", "IEnumerable"));
    }

    [Fact]
    public async Task HashSet_in_Dto_reports()
    {
        var code = """
            using System.Collections.Generic;
            class ProductDto {
                public {|#0:HashSet<int>|} CategoryIds { get; set; }
            }
            """;

        await VerifyWithPath(code,
            @"C:\repo\Modules\Catalogo\DTOs\ProductDto.cs",
            Verifier.Diagnostic(RuleIds.R006).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("DTOs", "List<T>", "HashSet"));
    }

    [Fact]
    public async Task List_in_Dto_is_clean()
    {
        var code = """
            using System.Collections.Generic;
            class OrderRequest {
                public List<string> Items { get; set; }
            }
            """;

        await VerifyWithPath(code,
            @"C:\repo\Modules\Pedidos\DTOs\Requests\OrderRequest.cs");
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Capa Domain → se debe usar List<T>
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task ICollection_in_Domain_reports()
    {
        var code = """
            using System.Collections.Generic;
            class Order {
                public {|#0:ICollection<string>|} Lines { get; private set; }
            }
            """;

        await VerifyWithPath(code,
            @"C:\repo\Modules\Pedidos\Domain\Order.cs",
            Verifier.Diagnostic(RuleIds.R006).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Domain", "List<T>", "ICollection"));
    }

    [Fact]
    public async Task ICollection_in_Domain_subdirectory_reports()
    {
        var code = """
            using System.Collections.Generic;
            class Invoice {
                public {|#0:ICollection<string>|} Lines { get; private set; }
            }
            """;

        await VerifyWithPath(code,
            @"C:\repo\Modules\Facturacion\Domain\Aggregates\Invoice.cs",
            Verifier.Diagnostic(RuleIds.R006).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Domain", "List<T>", "ICollection"));
    }

    [Fact]
    public async Task List_in_Domain_is_clean()
    {
        var code = """
            using System.Collections.Generic;
            class Order {
                public List<string> Lines { get; private set; }
            }
            """;

        await VerifyWithPath(code,
            @"C:\repo\Modules\Pedidos\Domain\Order.cs");
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Capa Entities → se debe usar ICollection<T>
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task List_in_Entity_reports()
    {
        var code = """
            using System.Collections.Generic;
            class OrderEntity {
                public {|#0:List<string>|} Lines { get; set; }
            }
            """;

        await VerifyWithPath(code,
            @"C:\repo\Modules\Pedidos\Entities\OrderEntity.cs",
            Verifier.Diagnostic(RuleIds.R006).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Entities", "ICollection<T>", "List"));
    }

    [Fact]
    public async Task IEnumerable_in_Entity_reports()
    {
        var code = """
            using System.Collections.Generic;
            class ProductEntity {
                public {|#0:IEnumerable<string>|} Tags { get; set; }
            }
            """;

        await VerifyWithPath(code,
            @"C:\repo\Modules\Catalogo\Entities\ProductEntity.cs",
            Verifier.Diagnostic(RuleIds.R006).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Entities", "ICollection<T>", "IEnumerable"));
    }

    [Fact]
    public async Task List_in_Entity_subdirectory_reports()
    {
        var code = """
            using System.Collections.Generic;
            class InvoiceEntity {
                public {|#0:List<string>|} Lines { get; set; }
            }
            """;

        await VerifyWithPath(code,
            @"C:\repo\Modules\Facturacion\Entities\Persistence\InvoiceEntity.cs",
            Verifier.Diagnostic(RuleIds.R006).WithLocation(0)
                .WithSeverity(DiagnosticSeverity.Warning)
                .WithArguments("Entities", "ICollection<T>", "List"));
    }

    [Fact]
    public async Task ICollection_in_Entity_is_clean()
    {
        var code = """
            using System.Collections.Generic;
            class OrderEntity {
                public ICollection<string> Lines { get; set; }
            }
            """;

        await VerifyWithPath(code,
            @"C:\repo\Modules\Pedidos\Entities\OrderEntity.cs");
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Fuera de las capas → no reportar
    // ═══════════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task ICollection_outside_Modulos_is_clean()
    {
        var code = """
            using System.Collections.Generic;
            class SomeService {
                public ICollection<string> Items { get; set; }
            }
            """;

        await VerifyWithPath(code, @"C:\repo\Services\SomeService.cs");
    }

    [Fact]
    public async Task Non_generic_property_is_clean()
    {
        var code = """
            class OrderRequest {
                public string Name  { get; set; }
                public int    Total { get; set; }
            }
            """;

        await VerifyWithPath(code,
            @"C:\repo\Modules\Pedidos\DTOs\Requests\OrderRequest.cs");
    }
}