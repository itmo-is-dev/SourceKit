using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SourceKit.Analyzers.Enumerable;

[Generator]
public sealed class KeepSpreadOperatorSimpleAnalyzer : IIncrementalGenerator
{
    public static readonly DiagnosticDescriptor Descriptor = new(
        id: "SK1302",
        title: "Keep the spread operator simple",
        messageFormat: "Extract the spread value to a variable, or use LINQ methods",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<SpreadElementSyntax> spreads = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is SpreadElementSyntax { Expression: not IdentifierNameSyntax },
                static (context, _) => (SpreadElementSyntax)context.Node)
            .WhereNotInGeneratedFile(static spread => spread.SyntaxTree);

        context.RegisterSourceOutput(
            spreads,
            static (context, spread) => context.ReportDiagnostic(Diagnostic.Create(Descriptor, spread.GetLocation())));
    }
}
