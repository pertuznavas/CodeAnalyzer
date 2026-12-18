using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CodeAnalyzer.CodeFixes.Base;

public abstract class CodeFixProviderBase : CodeFixProvider
{
    public sealed override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    protected static async Task<Diagnostic?> GetTargetDiagnosticAsync(
        CodeFixContext context,
        string ruleId,
        CancellationToken cancellationToken)
    {
        var diagnostic = context.Diagnostics.FirstOrDefault(d => d.Id == ruleId);
        if (diagnostic is not null)
            return diagnostic;

        var document = context.Document;
        _ = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        return context.Diagnostics.FirstOrDefault();
    }
}