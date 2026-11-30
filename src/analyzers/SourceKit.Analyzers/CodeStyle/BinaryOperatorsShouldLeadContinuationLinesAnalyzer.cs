using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace SourceKit.Analyzers.CodeStyle;

[Generator]
public sealed class BinaryOperatorsShouldLeadContinuationLinesAnalyzer : IIncrementalGenerator
{
    public const string DiagnosticId = "SK1601";

    public static readonly DiagnosticDescriptor Descriptor = new(
        id: DiagnosticId,
        title: "Logical and arithmetic operators should lead continuation lines",
        messageFormat: "Move the operator to the start of the continuation line",
        category: "Style",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<Diagnostic> diagnostics = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is BinaryExpressionSyntax binary && IsSupportedOperator(binary.OperatorToken),
                AnalyzeExpression)
            .Where(static diagnostic => diagnostic is not null)
            .Select(static (diagnostic, _) => diagnostic!)
            .WhereNotInGeneratedFile(static diagnostic => diagnostic.Location.SourceTree!);

        context.RegisterSourceOutput(
            diagnostics,
            static (context, diagnostic) => context.ReportDiagnostic(diagnostic));
    }

    internal static bool HasTrailingOperator(BinaryExpressionSyntax expression, TextLineCollection lines)
    {
        SyntaxToken operatorToken = expression.OperatorToken;

        if (IsSupportedOperator(operatorToken) is false
            || expression.ContainsDiagnostics || expression.ContainsDirectives || operatorToken.IsMissing
            || expression.Left.Span.IsEmpty || expression.Right.Span.IsEmpty)
        {
            return false;
        }

        int operatorLine = lines.IndexOf(operatorToken.SpanStart);

        return lines.IndexOf(expression.Left.Span.End - 1) == operatorLine
               && lines.IndexOf(expression.Right.SpanStart) > operatorLine;
    }

    private static bool IsSupportedOperator(SyntaxToken token)
        => token.Kind() is SyntaxKind.AmpersandAmpersandToken or SyntaxKind.BarBarToken
            or SyntaxKind.AmpersandToken or SyntaxKind.BarToken
            or SyntaxKind.PlusToken or SyntaxKind.MinusToken
            or SyntaxKind.SlashToken or SyntaxKind.AsteriskToken;

    private static Diagnostic? AnalyzeExpression(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var expression = (BinaryExpressionSyntax)context.Node;
        TextLineCollection lines = expression.SyntaxTree.GetText(cancellationToken).Lines;

        if (HasTrailingOperator(expression, lines) is false)
            return null;

        if (expression.OperatorToken.Kind() is SyntaxKind.AmpersandToken or SyntaxKind.BarToken
            && IsBooleanType(context.SemanticModel.GetTypeInfo(expression, cancellationToken).Type) is false)
        {
            return null;
        }

        return Diagnostic.Create(Descriptor, expression.OperatorToken.GetLocation());
    }

    private static bool IsBooleanType(ITypeSymbol? type)
        => type is { SpecialType: SpecialType.System_Boolean } or INamedTypeSymbol
        {
            ConstructedFrom.SpecialType: SpecialType.System_Nullable_T,
            TypeArguments: [{ SpecialType: SpecialType.System_Boolean }],
        };
}
