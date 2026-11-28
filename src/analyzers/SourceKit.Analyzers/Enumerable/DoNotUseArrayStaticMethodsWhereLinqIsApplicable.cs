using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SourceKit.Analyzers.Enumerable;

[Generator]
public sealed class DoNotUseArrayStaticMethodsWhereLinqIsApplicable : IIncrementalGenerator
{
    public const string DiagnosticId = "SK1303";

    public static readonly DiagnosticDescriptor Descriptor = new(
        id: DiagnosticId,
        title: "Use LINQ for array conversion and predicate operations",
        messageFormat: "Do not use Array.{0}",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<Diagnostic> diagnostics = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => IsCoveredInvocation(node),
                AnalyzeInvocation)
            .Where(static diagnostic => diagnostic is not null)
            .Select(static (diagnostic, _) => diagnostic!)
            .WhereNotInGeneratedFile(static diagnostic => diagnostic.Location.SourceTree!);

        context.RegisterSourceOutput(
            diagnostics,
            static (context, diagnostic) => context.ReportDiagnostic(diagnostic));
    }

    internal static bool IsCoveredArrayMethod(IMethodSymbol method)
    {
        return method is
        {
            IsStatic: true,
            ContainingType.SpecialType: SpecialType.System_Array,
        } && IsCoveredMethodName(method.Name);
    }

    private static bool IsCoveredInvocation(SyntaxNode node)
    {
        if (node is not InvocationExpressionSyntax invocation)
            return false;

        return invocation.Expression switch
        {
            SimpleNameSyntax name => IsCoveredMethodName(name.Identifier.ValueText),
            MemberAccessExpressionSyntax access => IsCoveredMethodName(access.Name.Identifier.ValueText),
            _ => false,
        };
    }

    private static bool IsCoveredMethodName(string name)
    {
        return name is nameof(Array.ConvertAll)
            or nameof(Array.Exists)
            or nameof(Array.TrueForAll)
            or nameof(Array.Find)
            or nameof(Array.FindLast)
            or nameof(Array.FindAll);
    }

    private static Diagnostic? AnalyzeInvocation(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        ISymbol? symbol = context.SemanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol;

        return symbol is IMethodSymbol method && IsCoveredArrayMethod(method)
            ? Diagnostic.Create(Descriptor, invocation.GetLocation(), method.Name)
            : null;
    }
}
