using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace SourceKit.Analyzers.CodeStyle;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MoveBinaryOperatorToContinuationLineCodeFixProvider))]
public sealed class MoveBinaryOperatorToContinuationLineCodeFixProvider : CodeFixProvider
{
    private const string Title = "Move operator to continuation line";

    private static readonly FixAllProvider FixAll = FixAllProvider.Create(
        static (context, document, diagnostics) => MoveOperatorsAsync(document, diagnostics, context.CancellationToken));

    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        [BinaryOperatorsShouldLeadContinuationLinesAnalyzer.DiagnosticId];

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
            ImmutableArray<TextChange> changes = CreateChanges(root, source, diagnostic.Location.SourceSpan);

            if (changes.IsEmpty)
                continue;

            var action = CodeAction.Create(
                Title,
                _ => Task.FromResult(document.WithText(source.WithChanges(changes))),
                nameof(MoveBinaryOperatorToContinuationLineCodeFixProvider));

            context.RegisterCodeFix(action, diagnostic);
        }
    }

    private static async Task<Document?> MoveOperatorsAsync(
        Document document,
        ImmutableArray<Diagnostic> diagnostics,
        CancellationToken cancellationToken)
    {
        SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken);

        if (root is null)
            return document;

        SourceText source = await document.GetTextAsync(cancellationToken);
        var changes = new List<TextChange>();
        var processedSpans = new HashSet<TextSpan>();

        foreach (Diagnostic diagnostic in diagnostics)
        {
            TextSpan span = diagnostic.Location.SourceSpan;

            if (processedSpans.Add(span))
                changes.AddRange(CreateChanges(root, source, span));
        }

        return document.WithText(source.WithChanges(changes));
    }

    private static ImmutableArray<TextChange> CreateChanges(SyntaxNode root, SourceText source, TextSpan span)
    {
        SyntaxToken token = root.FindToken(span.Start);
        if (token.Parent is not BinaryExpressionSyntax binary || token.Span.Equals(span) is false || token.Equals(binary.OperatorToken) is false
            || BinaryOperatorsShouldLeadContinuationLinesAnalyzer.HasTrailingOperator(binary, source.Lines) is false)
        {
            return [];
        }

        int removalStart = token.SpanStart;
        while (removalStart > binary.Left.Span.End && source[removalStart - 1] is ' ' or '\t')
            removalStart--;

        int lineEnd = source.Lines.GetLineFromPosition(token.SpanStart).End;
        int removalEnd = token.Span.End;
        while (removalEnd < lineEnd && source[removalEnd] is ' ' or '\t')
            removalEnd++;

        return
        [
            new TextChange(TextSpan.FromBounds(removalStart, removalEnd), removalEnd < lineEnd ? " " : string.Empty),
            new TextChange(new TextSpan(binary.Right.SpanStart, 0), token.Text + " "),
        ];
    }
}
