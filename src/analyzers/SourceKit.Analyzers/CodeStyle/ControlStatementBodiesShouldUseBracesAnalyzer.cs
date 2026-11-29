using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace SourceKit.Analyzers.CodeStyle;

[Generator]
public sealed class ControlStatementBodiesShouldUseBracesAnalyzer : IIncrementalGenerator
{
    public const string DiagnosticId = "SK1602";

    public static readonly DiagnosticDescriptor Descriptor = new(
        id: DiagnosticId,
        title: "Use braces around control statement bodies",
        messageFormat: "Use braces around the body of this control statement",
        category: "Style",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<SyntaxToken?> keywords = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is IfStatementSyntax { Statement: not BlockSyntax }
                    or ForStatementSyntax { Statement: not BlockSyntax }
                    or WhileStatementSyntax { Statement: not BlockSyntax }
                    or DoStatementSyntax { Statement: not BlockSyntax }
                    or CommonForEachStatementSyntax { Statement: not BlockSyntax },
                AnalyzeStatement)
            .Where(static keyword => keyword.HasValue)
            .WhereNotInGeneratedFile(static keyword => keyword!.Value.SyntaxTree!);

        context.RegisterSourceOutput(
            keywords,
            static (context, keyword) =>
            {
                if (keyword is { } token)
                    context.ReportDiagnostic(Diagnostic.Create(Descriptor, token.GetLocation()));
            });
    }

    private static SyntaxToken? AnalyzeStatement(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        if (HasValidHeaderAndBody(context.Node) is false)
            return null;

        return context.Node switch
        {
            IfStatementSyntax statement when HasMultilineCondition(statement, cancellationToken) => statement.IfKeyword,
            ForStatementSyntax statement => statement.ForKeyword,
            WhileStatementSyntax statement => statement.WhileKeyword,
            DoStatementSyntax { ContainsDiagnostics: false } statement => statement.DoKeyword,
            CommonForEachStatementSyntax statement => statement.ForEachKeyword,
            _ => null,
        };
    }

    private static bool HasValidHeaderAndBody(SyntaxNode statement)
    {
        foreach (SyntaxNodeOrToken part in statement.ChildNodesAndTokens())
        {
            if (part.AsNode() is StatementSyntax body)
                return body.IsMissing is false;

            if (part.IsMissing || part.ContainsDiagnostics)
                return false;
        }

        return false;
    }

    private static bool HasMultilineCondition(IfStatementSyntax statement, CancellationToken cancellationToken)
    {
        var header = TextSpan.FromBounds(statement.OpenParenToken.SpanStart, statement.CloseParenToken.Span.End);
        FileLinePositionSpan lines = statement.SyntaxTree.GetLineSpan(header, cancellationToken);

        return lines.StartLinePosition.Line != lines.EndLinePosition.Line;
    }
}
