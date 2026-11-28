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
        title: "AND and OR operators should lead continuation lines",
        messageFormat: "Move the AND or OR operator to the start of the continuation line",
        category: "Style",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<ExpressionSyntax> conditions = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is IfStatementSyntax { OpenParenToken.IsMissing: false, CloseParenToken.IsMissing: false },
                static (context, _) => ((IfStatementSyntax)context.Node).Condition)
            .WhereNotInGeneratedFile(static condition => condition.SyntaxTree);

        context.RegisterSourceOutput(conditions, AnalyzeCondition);
    }

    internal static bool HasTrailingOperator(BinaryExpressionSyntax expression, TextLineCollection lines)
    {
        SyntaxToken operatorToken = expression.OperatorToken;

        if (operatorToken.Kind() is not (SyntaxKind.AmpersandAmpersandToken or SyntaxKind.BarBarToken
                or SyntaxKind.AmpersandToken or SyntaxKind.BarToken)
            || expression.ContainsDiagnostics || expression.ContainsDirectives || operatorToken.IsMissing
            || expression.Left.Span.IsEmpty || expression.Right.Span.IsEmpty)
        {
            return false;
        }

        int operatorLine = lines.IndexOf(operatorToken.SpanStart);

        return lines.IndexOf(expression.Left.Span.End - 1) == operatorLine
            && lines.IndexOf(expression.Right.SpanStart) > operatorLine;
    }

    private static void AnalyzeCondition(SourceProductionContext context, ExpressionSyntax condition)
    {
        if (condition.ContainsDiagnostics)
            return;

        TextLineCollection lines = condition.SyntaxTree.GetText(context.CancellationToken).Lines;

        foreach (SyntaxNode node in condition.DescendantNodesAndSelf(
                     descendIntoChildren: static node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)))
        {
            if (node is BinaryExpressionSyntax binary && HasTrailingOperator(binary, lines))
                context.ReportDiagnostic(Diagnostic.Create(Descriptor, binary.OperatorToken.GetLocation()));
        }
    }
}
