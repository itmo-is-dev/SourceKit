using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Options;
using Microsoft.CodeAnalysis.Text;

namespace SourceKit.Analyzers.CodeStyle;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(SeparateToDictionaryAsyncArgumentsCodeFixProvider))]
public sealed class SeparateToDictionaryAsyncArgumentsCodeFixProvider : CodeFixProvider
{
    private const string Title = "Place arguments on separate lines";

    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        [ToDictionaryAsyncArgumentsShouldBeOnSeparateLinesAnalyzer.DiagnosticId];

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        Document document = context.Document;
        SyntaxNode? root = await document.GetSyntaxRootAsync(context.CancellationToken);

        if (root is null)
            return;

        SourceText source = await document.GetTextAsync(context.CancellationToken);
        OptionSet options = await document.GetOptionsAsync(context.CancellationToken);
        string indentationUnit = options.GetOption(FormattingOptions.UseTabs, LanguageNames.CSharp)
            ? "\t"
            : new string(' ', options.GetOption(FormattingOptions.IndentationSize, LanguageNames.CSharp));

        foreach (Diagnostic diagnostic in context.Diagnostics)
        {
            SyntaxToken token = root.FindToken(diagnostic.Location.SourceSpan.Start);

            if (token.Parent is not ArgumentListSyntax argumentList || token != argumentList.OpenParenToken
                                                                    || argumentList.ContainsDiagnostics || argumentList.ContainsDirectives)
            {
                continue;
            }

            List<TextChange> changes = CreateChanges(argumentList, source, indentationUnit);

            if (changes.Count == 0)
                continue;

            var action = CodeAction.Create(
                Title,
                _ => Task.FromResult(document.WithText(source.WithChanges(changes))),
                nameof(SeparateToDictionaryAsyncArgumentsCodeFixProvider));

            context.RegisterCodeFix(action, diagnostic);
        }
    }

    private static List<TextChange> CreateChanges(ArgumentListSyntax argumentList, SourceText source, string indentationUnit)
    {
        TextLine callLine = source.Lines.GetLineFromPosition(argumentList.OpenParenToken.SpanStart);
        int indentEnd = callLine.Start;
        while (indentEnd < callLine.End && source[indentEnd] is ' ' or '\t')
            indentEnd++;

        string indentation = source.ToString(TextSpan.FromBounds(callLine.Start, indentEnd)) + indentationUnit;
        string continuation = GetLineBreak(source, callLine) + indentation;
        var changes = new List<TextChange>();

        for (var index = 0; index < argumentList.Arguments.Count; index++)
        {
            SyntaxToken delimiter = ToDictionaryAsyncArgumentsShouldBeOnSeparateLinesAnalyzer.GetDelimiter(argumentList, index);
            ArgumentSyntax argument = argumentList.Arguments[index];

            if (ToDictionaryAsyncArgumentsShouldBeOnSeparateLinesAnalyzer.NeedsLineBreak(argumentList, index, source.Lines) is false)
                continue;

            int whitespaceEnd = delimiter.Span.End;
            while (whitespaceEnd < argument.SpanStart && source[whitespaceEnd] is ' ' or '\t')
                whitespaceEnd++;

            changes.Add(new TextChange(TextSpan.FromBounds(delimiter.Span.End, whitespaceEnd), continuation));
        }

        return changes;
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
