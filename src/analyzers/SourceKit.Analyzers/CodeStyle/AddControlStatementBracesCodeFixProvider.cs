using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Text;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace SourceKit.Analyzers.CodeStyle;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(AddControlStatementBracesCodeFixProvider))]
public sealed class AddControlStatementBracesCodeFixProvider : CodeFixProvider
{
    private const string Title = "Add braces";

    private static readonly FixAllProvider FixAll = FixAllProvider.Create(
        static (context, document, diagnostics) => AddBracesAsync(document, diagnostics, context.CancellationToken));

    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        [ControlStatementBodiesShouldUseBracesAnalyzer.DiagnosticId];

    public override FixAllProvider GetFixAllProvider() => FixAll;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        Document document = context.Document;
        SyntaxNode? root = await document.GetSyntaxRootAsync(context.CancellationToken);

        if (root is null)
            return;

        foreach (Diagnostic diagnostic in context.Diagnostics)
        {
            StatementSyntax? statement = FindControlStatement(root, diagnostic.Location.SourceSpan);

            if (statement is null)
                continue;

            var action = CodeAction.Create(
                Title,
                _ => Task.FromResult(document.WithSyntaxRoot(root.ReplaceNode(statement, AddBraces(statement)))),
                nameof(AddControlStatementBracesCodeFixProvider));

            context.RegisterCodeFix(action, diagnostic);
        }
    }

    private static async Task<Document?> AddBracesAsync(
        Document document,
        ImmutableArray<Diagnostic> diagnostics,
        CancellationToken cancellationToken)
    {
        SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken);

        if (root is null)
            return document;

        IEnumerable<StatementSyntax> statements = diagnostics
            .Select(diagnostic => FindControlStatement(root, diagnostic.Location.SourceSpan))
            .OfType<StatementSyntax>()
            .Distinct();

        SyntaxNode updatedRoot = root.ReplaceNodes(statements, static (_, rewritten) => AddBraces(rewritten));

        return document.WithSyntaxRoot(updatedRoot);
    }

    private static StatementSyntax? FindControlStatement(SyntaxNode root, TextSpan keywordSpan)
    {
        if (root.FullSpan.Contains(keywordSpan) is false)
            return null;

        SyntaxToken keyword = root.FindToken(keywordSpan.Start);
        if (keyword.Span.Equals(keywordSpan) is false || keyword.Parent is not StatementSyntax statement
            || statement.ContainsDirectives || statement.ContainsDiagnostics)
        {
            return null;
        }

        return statement switch
        {
            IfStatementSyntax { Statement: not BlockSyntax } conditional when keyword.Equals(conditional.IfKeyword) => conditional,
            ForStatementSyntax { Statement: not BlockSyntax } loop when keyword.Equals(loop.ForKeyword) => loop,
            WhileStatementSyntax { Statement: not BlockSyntax } loop when keyword.Equals(loop.WhileKeyword) => loop,
            DoStatementSyntax { Statement: not BlockSyntax } loop when keyword.Equals(loop.DoKeyword) => loop,
            CommonForEachStatementSyntax { Statement: not BlockSyntax } loop when keyword.Equals(loop.ForEachKeyword) => loop,
            _ => null,
        };
    }

    private static StatementSyntax AddBraces(StatementSyntax statement)
    {
        return statement switch
        {
            IfStatementSyntax conditional => conditional.WithStatement(CreateBlock(conditional.Statement, conditional.Else is not null)),
            ForStatementSyntax loop => loop.WithStatement(CreateBlock(loop.Statement)),
            WhileStatementSyntax loop => loop.WithStatement(CreateBlock(loop.Statement)),
            DoStatementSyntax loop => loop.WithStatement(CreateBlock(loop.Statement)),
            CommonForEachStatementSyntax loop => loop.WithStatement(CreateBlock(loop.Statement)),
            _ => throw new ArgumentOutOfRangeException(nameof(statement)),
        };
    }

    private static BlockSyntax CreateBlock(StatementSyntax statement, bool followedByElse = false)
    {
        BlockSyntax block = Block(statement)
            .WithOpenBraceToken(Token(SyntaxKind.OpenBraceToken).WithTrailingTrivia(ElasticLineFeed))
            .WithAdditionalAnnotations(Formatter.Annotation);

        return followedByElse
            ? block.WithCloseBraceToken(Token(SyntaxKind.CloseBraceToken).WithTrailingTrivia(ElasticLineFeed))
            : block;
    }
}
