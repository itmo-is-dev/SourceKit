using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Simplification;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace SourceKit.Analyzers.Collections;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UseEmptyListPatternCodeFixProvider))]
public sealed class UseEmptyListPatternCodeFixProvider : CodeFixProvider
{
    public const string Title = "Use an empty list pattern";

    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [UseEmptyListPatternAnalyzer.DiagnosticId];

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        Document document = context.Document;
        SyntaxNode? root = await document.GetSyntaxRootAsync(context.CancellationToken);

        if (root is null)
            return;

        foreach (Diagnostic diagnostic in context.Diagnostics)
        {
            if (root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true) is not BinaryExpressionSyntax comparison
                || UseEmptyListPatternAnalyzer.FindLengthAccess(comparison) is not { } access)
            {
                continue;
            }

            IsPatternExpressionSyntax pattern = UseEmptyListPatternAnalyzer.CreatePattern(access.Expression);
            pattern = pattern.ReplaceNode(pattern.Expression, pattern.Expression.WithAdditionalAnnotations(Simplifier.Annotation));

            ParenthesizedExpressionSyntax replacement = ParenthesizedExpression(pattern)
                .WithTriviaFrom(comparison)
                .WithAdditionalAnnotations(Simplifier.Annotation, Formatter.Annotation);

            var action = CodeAction.Create(
                title: Title,
                createChangedDocument: _ => Task.FromResult(document.WithSyntaxRoot(root.ReplaceNode(comparison, replacement))),
                equivalenceKey: nameof(UseEmptyListPatternCodeFixProvider));

            context.RegisterCodeFix(action, diagnostic);
        }
    }
}
