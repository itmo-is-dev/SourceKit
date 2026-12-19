using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace SourceKit.Analyzers.CodeStyle;

[Generator]
public sealed class ToDictionaryAsyncArgumentsShouldBeOnSeparateLinesAnalyzer : IIncrementalGenerator
{
    public const string DiagnosticId = "SK1604";

    public static readonly DiagnosticDescriptor Descriptor = new(
        id: DiagnosticId,
        title: "ToDictionaryAsync arguments should be on separate lines",
        messageFormat: "Place each ToDictionaryAsync argument on a separate line",
        category: "Style",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<Diagnostic> diagnostics = context.SyntaxProvider
            .CreateSyntaxProvider(static (node, _) => IsToDictionaryAsyncInvocation(node), AnalyzeInvocation)
            .Where(static diagnostic => diagnostic is not null)
            .Select(static (diagnostic, _) => diagnostic!)
            .WhereNotInGeneratedFile(static diagnostic => diagnostic.Location.SourceTree!);

        context.RegisterSourceOutput(
            diagnostics,
            static (context, diagnostic) => context.ReportDiagnostic(diagnostic));
    }

    internal static bool NeedsLineBreak(ArgumentListSyntax argumentList, int argumentIndex, TextLineCollection lines)
    {
        int previousEnd = argumentIndex == 0
            ? argumentList.OpenParenToken.Span.End
            : argumentList.Arguments[argumentIndex - 1].Span.End;

        return lines.IndexOf(previousEnd - 1) == lines.IndexOf(argumentList.Arguments[argumentIndex].SpanStart);
    }

    internal static SyntaxToken GetDelimiter(ArgumentListSyntax argumentList, int argumentIndex)
        => argumentIndex == 0 ? argumentList.OpenParenToken : argumentList.Arguments.GetSeparator(argumentIndex - 1);

    private static bool IsToDictionaryAsyncInvocation(SyntaxNode node)
    {
        if (node is not InvocationExpressionSyntax invocation)
            return false;

        SimpleNameSyntax? name = invocation.Expression switch
        {
            SimpleNameSyntax simple => simple,
            MemberAccessExpressionSyntax access => access.Name,
            MemberBindingExpressionSyntax binding => binding.Name,
            _ => null,
        };

        return name?.Identifier.ValueText == "ToDictionaryAsync";
    }

    private static Diagnostic? AnalyzeInvocation(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        ArgumentListSyntax argumentList = invocation.ArgumentList;

        if (argumentList.Arguments.Count < 3 || argumentList.ContainsDiagnostics || argumentList.ContainsDirectives)
            return null;

        TextLineCollection lines = invocation.SyntaxTree.GetText(cancellationToken).Lines;
        if (HasSharedArgumentLine(argumentList, lines) is false)
            return null;

        if (context.SemanticModel.GetOperation(invocation, cancellationToken) is not IInvocationOperation operation)
            return null;

        Compilation compilation = context.SemanticModel.Compilation;

        return HasRequiredArguments(operation, compilation) && ReturnsDictionaryTask(operation.TargetMethod, compilation)
            ? Diagnostic.Create(Descriptor, argumentList.OpenParenToken.GetLocation())
            : null;
    }

    private static bool HasSharedArgumentLine(ArgumentListSyntax argumentList, TextLineCollection lines)
    {
        for (var index = 0; index < argumentList.Arguments.Count; index++)
        {
            if (NeedsLineBreak(argumentList, index, lines))
                return true;
        }

        return false;
    }

    private static bool HasRequiredArguments(IInvocationOperation operation, Compilation compilation)
    {
        ITypeSymbol? cancellationTokenType = compilation.GetTypeByMetadataName("System.Threading.CancellationToken");

        bool hasKeySelector = operation.Arguments.Any(argument => IsSelectorArgument(argument, "keySelector", compilation));
        bool hasValueSelector = operation.Arguments.Any(argument => IsSelectorArgument(argument, "elementSelector", compilation)
                                                                    || IsSelectorArgument(argument, "valueSelector", compilation));
        bool hasCancellationToken = operation.Arguments.Any(argument => argument is { IsImplicit: false, Parameter.Name: "cancellationToken" }
                                                                        && SymbolEqualityComparer.Default.Equals(argument.Parameter.Type, cancellationTokenType));

        return hasKeySelector && hasValueSelector && hasCancellationToken;
    }

    private static bool IsSelectorArgument(IArgumentOperation argument, string name, Compilation compilation)
    {
        if (argument.IsImplicit || argument.Parameter?.Name != name)
            return false;

        ITypeSymbol type = argument.Parameter.Type;

        if (type is INamedTypeSymbol { TypeArguments: [var delegateType] } expression
            && IsType(expression, compilation, "System.Linq.Expressions.Expression`1"))
        {
            type = delegateType;
        }

        return type is INamedTypeSymbol { TypeKind: TypeKind.Delegate, DelegateInvokeMethod: { ReturnsVoid: false, Parameters.Length: > 0 } };
    }

    private static bool ReturnsDictionaryTask(IMethodSymbol method, Compilation compilation)
    {
        if (method.ReturnType is not INamedTypeSymbol { TypeArguments: [INamedTypeSymbol resultType] } returnType)
            return false;

        if (IsType(returnType, compilation, "System.Threading.Tasks.Task`1") is false
            && IsType(returnType, compilation, "System.Threading.Tasks.ValueTask`1") is false)
        {
            return false;
        }

        return IsDictionaryType(resultType, compilation)
               || resultType.AllInterfaces.Any(type => IsDictionaryType(type, compilation));
    }

    private static bool IsDictionaryType(INamedTypeSymbol type, Compilation compilation)
        => IsType(type, compilation, "System.Collections.Generic.IDictionary`2")
           || IsType(type, compilation, "System.Collections.Generic.IReadOnlyDictionary`2");

    private static bool IsType(INamedTypeSymbol type, Compilation compilation, string metadataName)
        => SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, compilation.GetTypeByMetadataName(metadataName));
}
