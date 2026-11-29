using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace SourceKit.Analyzers.CodeStyle;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MultilineCodeBlocksShouldBeSeparatedAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "SK1600";

    public static readonly DiagnosticDescriptor Descriptor = new(
        id: DiagnosticId,
        title: "Separate multiline statements",
        messageFormat: "Separate multiline statements with a blank line",
        category: "Style",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly ImmutableArray<DiagnosticDescriptor> Diagnostics = [Descriptor];

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => Diagnostics;

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeStatementList, SyntaxKind.Block, SyntaxKind.SwitchSection, SyntaxKind.CompilationUnit);
    }

    private static bool IsStatementList(SyntaxNode node)
    {
        return node is BlockSyntax { Statements.Count: > 1 } or SwitchSectionSyntax { Statements.Count: > 1 }
            || node is CompilationUnitSyntax { Members.Count: > 1 } compilationUnit
            && compilationUnit.Members[0] is GlobalStatementSyntax
            && compilationUnit.Members[1] is GlobalStatementSyntax;
    }

    private static void AnalyzeStatementList(SyntaxNodeAnalysisContext context)
    {
        SyntaxNode node = context.Node;

        if (IsStatementList(node) is false)
            return;

        SyntaxList<StatementSyntax> statements = node switch
        {
            BlockSyntax block => block.Statements,
            SwitchSectionSyntax section => section.Statements,
            _ => default,
        };

        SyntaxList<MemberDeclarationSyntax> members = node is CompilationUnitSyntax compilationUnit ? compilationUnit.Members : default;
        SourceText source = node.SyntaxTree.GetText(context.CancellationToken);
        StatementSyntax? previous = null;
        var previousIsMultiline = false;
        var needsBlankLineBeforePrevious = false;
        var previousOwnsPrecedingBoundary = false;

        int count = statements.Count + members.Count;

        for (var index = 0; index < count; index++)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            StatementSyntax? current = members.Count > 0
                ? (members[index] as GlobalStatementSyntax)?.Statement
                : statements[index];

            bool currentIsMultiline = current is not null && IsMultiline(current, source.Lines);
            bool needsBlankLine = (previousIsMultiline || currentIsMultiline)
                && previous is not null
                && current is not null
                && NeedsBlankLine(source, node, previous, current);

            if (previous is not null && previousIsMultiline && (previousOwnsPrecedingBoundary || needsBlankLine))
            {
                ReportDiagnostic(
                    context,
                    previous,
                    needsBlankLineBeforePrevious,
                    needsBlankLine ? current : null);
            }

            // When both statements are multiline, the preceding statement owns the shared boundary.
            previousOwnsPrecedingBoundary = needsBlankLine && previousIsMultiline is false;
            needsBlankLineBeforePrevious = needsBlankLine;
            previousIsMultiline = currentIsMultiline;
            previous = current;
        }

        if (previous is not null && previousIsMultiline && previousOwnsPrecedingBoundary)
            ReportDiagnostic(context, previous, needsBlankLineBeforePrevious, following: null);
    }

    private static bool IsMultiline(StatementSyntax statement, TextLineCollection lines)
    {
        return statement.Span.IsEmpty is false
            && lines.IndexOf(statement.SpanStart) != lines.IndexOf(statement.Span.End - 1);
    }

    private static bool NeedsBlankLine(
        SourceText source,
        SyntaxNode statementList,
        StatementSyntax previous,
        StatementSyntax current)
    {
        if (previous.Span.IsEmpty || current.Span.IsEmpty || previous.ContainsDiagnostics || current.ContainsDiagnostics)
            return false;

        TextLineCollection lines = source.Lines;
        int previousEndLine = lines.IndexOf(previous.Span.End - 1);
        int currentStartLine = lines.IndexOf(current.SpanStart);

        for (int index = previousEndLine + 1; index < currentStartLine; index++)
        {
            TextLine line = lines[index];
            int position = line.Start;

            while (position < line.End && char.IsWhiteSpace(source[position]))
            {
                position++;
            }

            if (position == line.End && statementList.FindTrivia(line.Start).Kind() is SyntaxKind.WhitespaceTrivia or SyntaxKind.EndOfLineTrivia)
                return false;
        }

        return true;
    }

    private static void ReportDiagnostic(
        SyntaxNodeAnalysisContext context,
        StatementSyntax statement,
        bool needsBlankLineBefore,
        StatementSyntax? following)
    {
        Location location = statement.GetFirstToken().GetLocation();
        ImmutableArray<Location>.Builder additionalLocations = ImmutableArray.CreateBuilder<Location>();

        if (needsBlankLineBefore)
            additionalLocations.Add(location);

        if (following is not null)
            additionalLocations.Add(following.GetFirstToken().GetLocation());

        context.ReportDiagnostic(Diagnostic.Create(Descriptor, location, additionalLocations: additionalLocations));
    }
}
