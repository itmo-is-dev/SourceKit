using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace SourceKit.Analyzers.CodeStyle;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RedundantIsFalseSuppressor : DiagnosticSuppressor
{
    private static readonly SuppressionDescriptor Descriptor = new(
        id: "SKSP2001",
        suppressedDiagnosticId: "IDE0100",
        justification: "Negating a boolean expression is more explicit with 'is false'");

    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions => [Descriptor];

    public override void ReportSuppressions(SuppressionAnalysisContext context)
    {
        foreach (Diagnostic diagnostic in context.ReportedDiagnostics)
        {
            SyntaxTree? syntaxTree = diagnostic.Location.SourceTree;
            SyntaxNode? node = syntaxTree?.GetRoot().FindNode(diagnostic.Location.SourceSpan);

            if (node is not IsPatternExpressionSyntax pattern)
                continue;

            if (pattern.Pattern is not ConstantPatternSyntax constantPattern)
                continue;

            if (constantPattern.Expression is not LiteralExpressionSyntax expression)
                continue;

            if (expression.Token.IsKind(SyntaxKind.FalseKeyword) is false)
                continue;

            context.ReportSuppression(Suppression.Create(Descriptor, diagnostic));
        }
    }
}
