using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Simplification;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace SourceKit.Analyzers.Nullable;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UseCorrectNullCheckCodeFixProvider))]
public sealed class UseCorrectNullCheckCodeFixProvider : CodeFixProvider
{
    public const string Title = "Use pattern matching for null checks";

    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [UseCorrectNullCheckAnalyzer.DiagnosticId];

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        Document document = context.Document;
        CancellationToken cancellationToken = context.CancellationToken;
        SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken);
        SemanticModel? semanticModel = await document.GetSemanticModelAsync(cancellationToken);

        if (root is null || semanticModel is null)
            return;

        foreach (Diagnostic diagnostic in context.Diagnostics)
        {
            if (root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true) is not BinaryExpressionSyntax comparison
                || comparison.ContainsDirectives
                || semanticModel.GetOperation(comparison, cancellationToken) is not IBinaryOperation operation
                || CanReplace(operation) is false)
            {
                continue;
            }

            ExpressionSyntax replacement = CreateReplacement(comparison);
            var action = CodeAction.Create(
                title: Title,
                createChangedDocument: _ => Task.FromResult(document.WithSyntaxRoot(root.ReplaceNode(comparison, replacement))),
                equivalenceKey: nameof(UseCorrectNullCheckCodeFixProvider));

            context.RegisterCodeFix(action, diagnostic);
        }
    }

    private static bool CanReplace(IBinaryOperation comparison)
    {
        if (CanUseInPattern(comparison.LeftOperand) is false || CanUseInPattern(comparison.RightOperand) is false)
            return false;

        if (comparison.OperatorMethod is null or { ContainingType.SpecialType: SpecialType.System_String })
            return true;

        // A lifted equality operator is never called when one of the operands is null.
        return comparison.IsLifted
            && comparison.LeftOperand.Type?.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T
            && comparison.RightOperand.Type?.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T;
    }

    private static bool CanUseInPattern(IOperation operand)
    {
        while (operand is IConversionOperation { IsImplicit: true } conversion)
        {
            if (conversion.Conversion.IsUserDefined)
                return false;

            operand = conversion.Operand;
        }

        return operand.Type?.TypeKind is not TypeKind.Dynamic;
    }

    private static ExpressionSyntax CreateReplacement(BinaryExpressionSyntax comparison)
    {
        BinaryExpressionSyntax innerComparison = comparison.WithoutTrivia();
        bool nullIsLeftOperand = UseCorrectNullCheckAnalyzer.IsNullLiteral(innerComparison.Left);
        ExpressionSyntax nullOperand = nullIsLeftOperand ? innerComparison.Left : innerComparison.Right;
        ExpressionSyntax value = nullIsLeftOperand ? innerComparison.Right : innerComparison.Left;

        SyntaxTriviaList operatorTrivia = innerComparison.OperatorToken.LeadingTrivia
            .AddRange(innerComparison.OperatorToken.TrailingTrivia);

        SyntaxTriviaList removedTrivia = nullIsLeftOperand
            ? TriviaList(nullOperand.DescendantTrivia()).AddRange(operatorTrivia)
            : operatorTrivia.AddRange(nullOperand.DescendantTrivia());

        ParenthesizedExpressionSyntax operand = ParenthesizedExpression(value.WithoutTrivia())
            .WithTriviaFrom(value)
            .WithAdditionalAnnotations(Simplifier.Annotation);

        SyntaxToken isKeyword = Token(SyntaxKind.IsKeyword);

        if (removedTrivia.Any(static trivia => trivia.Kind() is not (SyntaxKind.WhitespaceTrivia or SyntaxKind.EndOfLineTrivia)))
        {
            var leadingWhitespace = 0;

            while (removedTrivia[leadingWhitespace].IsKind(SyntaxKind.WhitespaceTrivia))
            {
                leadingWhitespace++;
            }

            SyntaxTriviaList leadingTrivia = removedTrivia[leadingWhitespace].IsKind(SyntaxKind.EndOfLineTrivia)
                ? default
                : TriviaList(Space);

            isKeyword = isKeyword.WithTrailingTrivia(leadingTrivia.AddRange(removedTrivia.Skip(leadingWhitespace)));
        }

        PatternSyntax pattern = ConstantPattern(LiteralExpression(SyntaxKind.NullLiteralExpression));

        if (innerComparison.IsKind(SyntaxKind.NotEqualsExpression))
            pattern = UnaryPattern(Token(SyntaxKind.NotKeyword), pattern);

        return ParenthesizedExpression(IsPatternExpression(operand, isKeyword, pattern))
            .WithTriviaFrom(comparison)
            .WithAdditionalAnnotations(Simplifier.Annotation, Formatter.Annotation);
    }
}
