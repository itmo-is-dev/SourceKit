using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace SourceKit.Analyzers.CodeStyle;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(SeparateMultilineCodeBlocksCodeFixProvider))]
public sealed class SeparateMultilineCodeBlocksCodeFixProvider : CodeFixProvider
{
    private const string Title = "Separate statements with a blank line";

    private static readonly FixAllProvider FixAll = FixAllProvider.Create(
        static (context, document, diagnostics) => SeparateStatementsAsync(document, diagnostics, context.CancellationToken));

    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        [MultilineCodeBlocksShouldBeSeparatedAnalyzer.DiagnosticId];

    public override FixAllProvider GetFixAllProvider() => FixAll;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        Document document = context.Document;
        SyntaxNode? root = await document.GetSyntaxRootAsync(context.CancellationToken);

        if (root is null)
            return;

        SourceText source = await document.GetTextAsync(context.CancellationToken);

        foreach (Diagnostic diagnostic in context.Diagnostics)
        {
            var changes = new HashSet<TextChange>();
            AddChanges(root, source, diagnostic, changes);

            if (changes.Count == 0)
                continue;

            var action = CodeAction.Create(
                Title,
                _ => Task.FromResult(document.WithText(source.WithChanges(changes))),
                nameof(SeparateMultilineCodeBlocksCodeFixProvider));

            context.RegisterCodeFix(action, diagnostic);
        }
    }

    private static async Task<Document?> SeparateStatementsAsync(
        Document document,
        ImmutableArray<Diagnostic> diagnostics,
        CancellationToken cancellationToken)
    {
        SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken);

        if (root is null)
            return document;

        SourceText source = await document.GetTextAsync(cancellationToken);
        var changes = new HashSet<TextChange>();

        foreach (Diagnostic diagnostic in diagnostics)
        {
            cancellationToken.ThrowIfCancellationRequested();
            AddChanges(root, source, diagnostic, changes);
        }

        return document.WithText(source.WithChanges(changes));
    }

    private static void AddChanges(SyntaxNode root, SourceText source, Diagnostic diagnostic, HashSet<TextChange> changes)
    {
        IReadOnlyList<Location> locations = diagnostic.AdditionalLocations;

        for (var index = 0; index < locations.Count; index++)
        {
            if (FindChange(root, source, locations[index].SourceSpan) is { } change)
                changes.Add(change);
        }
    }

    private static TextChange? FindChange(SyntaxNode root, SourceText source, TextSpan span)
    {
        if (span.IsEmpty || root.FullSpan.Contains(span) is false)
            return null;

        SyntaxToken token = root.FindToken(span.Start);
        if (token.Span.Equals(span) is false || FindStatement(token) is not { } current
            || FindPreviousStatement(current) is not { } previous || previous.ContainsDiagnostics || current.ContainsDiagnostics
            || HasUnsafeTrivia(previous.GetTrailingTrivia()) || HasUnsafeTrivia(current.GetLeadingTrivia()))
        {
            return null;
        }

        int previousEnd = previous.Span.End;
        foreach (SyntaxTrivia trivia in previous.GetTrailingTrivia())
        {
            if (trivia.Kind() is not (SyntaxKind.WhitespaceTrivia or SyntaxKind.EndOfLineTrivia))
                previousEnd = trivia.Span.End;
        }

        TextLine previousLine = source.Lines.GetLineFromPosition(previousEnd - 1);
        string lineBreak = GetLineBreak(source, previousLine);

        if (previousLine.EndIncludingLineBreak <= current.SpanStart && previousLine.EndIncludingLineBreak > previousLine.End)
        {
            return new TextChange(new TextSpan(previousLine.EndIncludingLineBreak, 0), lineBreak);
        }

        int whitespaceEnd = previousEnd;
        while (whitespaceEnd < current.SpanStart && source[whitespaceEnd] is ' ' or '\t')
            whitespaceEnd++;

        TextLine previousStartLine = source.Lines.GetLineFromPosition(previous.SpanStart);
        int indentEnd = previousStartLine.Start;
        while (indentEnd < previousStartLine.End && source[indentEnd] is ' ' or '\t')
            indentEnd++;

        var indentation = source.ToString(TextSpan.FromBounds(previousStartLine.Start, indentEnd));

        return new TextChange(TextSpan.FromBounds(previousEnd, whitespaceEnd), lineBreak + lineBreak + indentation);
    }

    private static StatementSyntax? FindStatement(SyntaxToken token)
    {
        for (SyntaxNode? node = token.Parent; node is not null && node.SpanStart == token.SpanStart; node = node.Parent)
        {
            if (node is StatementSyntax { Parent: BlockSyntax or SwitchSectionSyntax or GlobalStatementSyntax } statement)
                return statement;
        }

        return null;
    }

    private static StatementSyntax? FindPreviousStatement(StatementSyntax statement)
    {
        if (statement.Parent is GlobalStatementSyntax { Parent: CompilationUnitSyntax unit } global)
        {
            int memberIndex = unit.Members.IndexOf(global);

            return memberIndex > 0 && unit.Members[memberIndex - 1] is GlobalStatementSyntax previous
                ? previous.Statement
                : null;
        }

        SyntaxList<StatementSyntax> statements = statement.Parent switch
        {
            BlockSyntax block => block.Statements,
            SwitchSectionSyntax section => section.Statements,
            _ => default,
        };

        int index = statements.IndexOf(statement);

        return index > 0 ? statements[index - 1] : null;
    }

    private static bool HasUnsafeTrivia(SyntaxTriviaList triviaList)
    {
        foreach (SyntaxTrivia trivia in triviaList)
        {
            if (trivia.IsDirective || trivia.Kind() is SyntaxKind.DisabledTextTrivia or SyntaxKind.SkippedTokensTrivia)
                return true;
        }

        return false;
    }

    private static string GetLineBreak(SourceText source, TextLine line)
    {
        if (line.EndIncludingLineBreak == line.End && line.LineNumber > 0)
            line = source.Lines[line.LineNumber - 1];

        return line.EndIncludingLineBreak > line.End
            ? source.ToString(TextSpan.FromBounds(line.End, line.EndIncludingLineBreak))
            : "\n";
    }
}
