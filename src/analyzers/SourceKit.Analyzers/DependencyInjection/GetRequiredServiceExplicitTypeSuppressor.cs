using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace SourceKit.Analyzers.DependencyInjection;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GetRequiredServiceExplicitTypeSuppressor : DiagnosticSuppressor
{
    private static readonly SuppressionDescriptor Descriptor = new(
        id: "SKSP1000",
        suppressedDiagnosticId: "IDE0008",
        justification: "The initializer's final method returns its own type parameter");

    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions { get; } = [Descriptor];

    public override void ReportSuppressions(SuppressionAnalysisContext context)
    {
        foreach (Diagnostic diagnostic in context.ReportedDiagnostics)
        {
            SyntaxTree? syntaxTree = diagnostic.Location.SourceTree;
            SyntaxNode? node = syntaxTree?.GetRoot(context.CancellationToken).FindNode(diagnostic.Location.SourceSpan);

            if (node is not IdentifierNameSyntax identifier)
                continue;

            if (identifier.Identifier.ValueText != "var")
                continue;

            if (identifier.Parent is not VariableDeclarationSyntax variableDeclaration)
                continue;

            if (variableDeclaration.Variables is not [var variableDeclarator])
                continue;

            if (variableDeclarator.Initializer is not { Value: var initializer })
                continue;

            if (FindFinalInvocation(initializer) is not { } invocation)
                continue;

            SemanticModel semanticModel = context.GetSemanticModel(invocation.SyntaxTree);
            SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(invocation, context.CancellationToken);

            if (symbolInfo.Symbol is not IMethodSymbol method)
                continue;

            IMethodSymbol definition = (method.ReducedFrom ?? method).OriginalDefinition;

            if (definition.TypeParameters is not [var typeParameter]
                || SymbolEqualityComparer.Default.Equals(definition.ReturnType, typeParameter) is false)
                continue;

            context.ReportSuppression(Suppression.Create(Descriptor, diagnostic));
        }
    }

    private static InvocationExpressionSyntax? FindFinalInvocation(ExpressionSyntax expression)
    {
        while (true)
        {
            switch (expression)
            {
                case ParenthesizedExpressionSyntax parenthesized:
                    expression = parenthesized.Expression;
                    break;
                case ConditionalAccessExpressionSyntax conditionalAccess:
                    expression = conditionalAccess.WhenNotNull;
                    break;
                case PostfixUnaryExpressionSyntax postfix
                    when postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                    expression = postfix.Operand;
                    break;
                default:
                    return expression as InvocationExpressionSyntax;
            }
        }
    }
}
