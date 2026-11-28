using System.Linq.Expressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using SourceKit.Extensions;

namespace SourceKit.Analyzers.Nullable;

[Generator]
public sealed class UseCorrectNullCheckAnalyzer : IIncrementalGenerator
{
    public const string DiagnosticId = "SK1202";

    public static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "Use pattern matching for null checks",
        "Use '{0}' for null checks",
        "Usage",
        DiagnosticSeverity.Error,
        true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<Diagnostic> diagnostics = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is BinaryExpressionSyntax comparison && IsNullComparison(comparison),
                AnalyzeComparison)
            .Where(static diagnostic => diagnostic is not null)
            .Select(static (diagnostic, _) => diagnostic!)
            .WhereNotInGeneratedFile(static diagnostic => diagnostic.Location.SourceTree!);

        context.RegisterSourceOutput(
            diagnostics,
            static (context, diagnostic) => context.ReportDiagnostic(diagnostic));
    }

    internal static bool IsNullLiteral(ExpressionSyntax operand)
    {
        while (operand is ParenthesizedExpressionSyntax parenthesized)
        {
            operand = parenthesized.Expression;
        }

        return operand.IsKind(SyntaxKind.NullLiteralExpression);
    }

    private static bool IsNullComparison(BinaryExpressionSyntax comparison)
    {
        return comparison.Kind() is SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression
            && (IsNullLiteral(comparison.Left) || IsNullLiteral(comparison.Right));
    }

    private static Diagnostic? AnalyzeComparison(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var comparison = (BinaryExpressionSyntax)context.Node;
        bool isEquality = comparison.IsKind(SyntaxKind.EqualsExpression);

        ExpressionSyntax operand = IsNullLiteral(comparison.Left) ? comparison.Right : comparison.Left;
        ITypeSymbol? operandType = context.SemanticModel.GetTypeInfo(operand, cancellationToken).Type;

        if (operandType is null
            or { TypeKind: TypeKind.Error or TypeKind.Pointer or TypeKind.FunctionPointer }
            or { IsValueType: true, OriginalDefinition.SpecialType: not SpecialType.System_Nullable_T })
        {
            return null;
        }

        return IsInExpressionTree(comparison, context.SemanticModel, cancellationToken)
            ? null
            : Diagnostic.Create(Descriptor, comparison.GetLocation(), isEquality ? "is null" : "is not null");
    }

    private static bool IsInExpressionTree(
        BinaryExpressionSyntax comparison,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        INamedTypeSymbol? expressionTreeType = semanticModel.Compilation.FindTypeSymbol(typeof(Expression<>));

        if (expressionTreeType is null)
            return false;

        for (IOperation? operation = semanticModel.GetOperation(comparison, cancellationToken)?.Parent;
             operation is not null;
             operation = operation.Parent)
        {
            if (operation is IConversionOperation { Operand: IAnonymousFunctionOperation, Type: INamedTypeSymbol type }
                && SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, expressionTreeType))
            {
                return true;
            }
        }

        return false;
    }
}
