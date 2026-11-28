using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace SourceKit.Analyzers.CodeStyle;

[Generator]
public sealed class MultilineCodeBlocksShouldBeSeparatedAnalyzer : IIncrementalGenerator
{
    public const string DiagnosticId = "SK1600";

    public static readonly DiagnosticDescriptor Descriptor = new(
        id: DiagnosticId,
        title: "Separate multiline statements",
        messageFormat: "Separate multiline statements with a blank line",
        category: "Style",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<SyntaxNode> statementLists = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => IsStatementList(node),
                static (context, _) => context.Node)
            .WhereNotInGeneratedFile(static node => node.SyntaxTree);

        context.RegisterSourceOutput(statementLists, AnalyzeStatementList);
    }

    private static bool IsStatementList(SyntaxNode node)
    {
        return node is BlockSyntax { Statements.Count: > 1 } or SwitchSectionSyntax { Statements.Count: > 1 }
            || node is CompilationUnitSyntax { Members.Count: > 1 } compilationUnit
            && compilationUnit.Members[0] is GlobalStatementSyntax
            && compilationUnit.Members[1] is GlobalStatementSyntax;
    }

    private static void AnalyzeStatementList(SourceProductionContext context, SyntaxNode node)
    {
        SourceText source = node.SyntaxTree.GetText(context.CancellationToken);

        if (node is CompilationUnitSyntax compilationUnit)
        {
            for (var index = 1; index < compilationUnit.Members.Count; index++)
            {
                if (compilationUnit.Members[index - 1] is GlobalStatementSyntax previous
                    && compilationUnit.Members[index] is GlobalStatementSyntax current)
                {
                    AnalyzeBoundary(context, source, node, previous.Statement, current.Statement);
                }
            }

            return;
        }

        SyntaxList<StatementSyntax> statements = node is BlockSyntax block
            ? block.Statements
            : ((SwitchSectionSyntax)node).Statements;

        for (var index = 1; index < statements.Count; index++)
        {
            AnalyzeBoundary(context, source, node, statements[index - 1], statements[index]);
        }
    }

    private static void AnalyzeBoundary(
        SourceProductionContext context,
        SourceText source,
        SyntaxNode statementList,
        StatementSyntax previous,
        StatementSyntax current)
    {
        if (previous.Span.IsEmpty || current.Span.IsEmpty || previous.ContainsDiagnostics || current.ContainsDiagnostics)
            return;

        TextLineCollection lines = source.Lines;
        int previousEndLine = lines.IndexOf(previous.Span.End - 1);
        int currentStartLine = lines.IndexOf(current.SpanStart);

        if (lines.IndexOf(previous.SpanStart) == previousEndLine && lines.IndexOf(current.Span.End - 1) == currentStartLine)
            return;

        for (int index = previousEndLine + 1; index < currentStartLine; index++)
        {
            TextLine line = lines[index];
            int position = line.Start;

            while (position < line.End && char.IsWhiteSpace(source[position]))
            {
                position++;
            }

            if (position == line.End && statementList.FindTrivia(line.Start).Kind() is SyntaxKind.WhitespaceTrivia or SyntaxKind.EndOfLineTrivia)
                return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Descriptor, current.GetFirstToken().GetLocation()));
    }
}
