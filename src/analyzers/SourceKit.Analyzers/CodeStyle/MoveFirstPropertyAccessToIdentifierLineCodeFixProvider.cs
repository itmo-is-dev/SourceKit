using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace SourceKit.Analyzers.CodeStyle;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MoveFirstPropertyAccessToIdentifierLineCodeFixProvider))]
public sealed class MoveFirstPropertyAccessToIdentifierLineCodeFixProvider : CodeFixProvider
{
    private const string Title = "Move property chain to identifier line";

    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        [FirstPropertyAccessShouldStayOnIdentifierLineAnalyzer.DiagnosticId];

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        Document document = context.Document;
        SyntaxNode? root = await document.GetSyntaxRootAsync(context.CancellationToken);

        if (root is null)
            return;

        SourceText source = await document.GetTextAsync(context.CancellationToken);

        foreach (Diagnostic diagnostic in context.Diagnostics)
        {
            var changes = new List<TextChange>(diagnostic.AdditionalLocations.Count + 1);

            foreach (Location location in diagnostic.AdditionalLocations.Prepend(diagnostic.Location))
            {
                SyntaxToken token = root.FindToken(location.SourceSpan.Start);

                if (token.Parent is not MemberAccessExpressionSyntax access
                    || token != access.OperatorToken
                    || FirstPropertyAccessShouldStayOnIdentifierLineAnalyzer.HasSeparatedPropertyAccess(access, source.Lines) is false)
                {
                    continue;
                }

                var gap = TextSpan.FromBounds(access.Expression.Span.End, access.Name.SpanStart);
                changes.Add(new TextChange(gap, token.Text));
            }

            if (changes.Count == 0)
                continue;

            var action = CodeAction.Create(
                Title,
                _ => Task.FromResult(document.WithText(source.WithChanges(changes))),
                nameof(MoveFirstPropertyAccessToIdentifierLineCodeFixProvider));

            context.RegisterCodeFix(action, diagnostic);
        }
    }
}
