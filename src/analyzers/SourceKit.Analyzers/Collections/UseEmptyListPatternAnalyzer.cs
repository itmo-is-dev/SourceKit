using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace SourceKit.Analyzers.Collections;

[Generator]
public sealed class UseEmptyListPatternAnalyzer : IIncrementalGenerator
{
    public const string DiagnosticId = "SK1502";

    public static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        "Use an empty list pattern",
        "Use 'is []' to check whether the collection is empty",
        "Usage",
        DiagnosticSeverity.Error,
        true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<Diagnostic> diagnostics = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is BinaryExpressionSyntax comparison && FindLengthAccess(comparison) is not null,
                AnalyzeComparison)
            .Where(static diagnostic => diagnostic is not null)
            .Select(static (diagnostic, _) => diagnostic!)
            .WhereNotInGeneratedFile(static diagnostic => diagnostic.Location.SourceTree!);

        context.RegisterSourceOutput(diagnostics, static (context, diagnostic) => context.ReportDiagnostic(diagnostic));
    }

    internal static MemberAccessExpressionSyntax? FindLengthAccess(BinaryExpressionSyntax comparison)
    {
        if (comparison.IsKind(SyntaxKind.EqualsExpression) is false)
            return null;

        return comparison switch
        {
            { Left: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Length" } access, Right: LiteralExpressionSyntax { Token.Value: 0 } } => access,
            { Right: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Length" } access, Left: LiteralExpressionSyntax { Token.Value: 0 } } => access,
            _ => null,
        };
    }

    internal static IsPatternExpressionSyntax CreatePattern(ExpressionSyntax receiver)
    {
        return IsPatternExpression(ParenthesizedExpression(receiver.WithoutTrivia()), ListPattern([]));
    }

    private static Diagnostic? AnalyzeComparison(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var comparison = (BinaryExpressionSyntax)context.Node;
        MemberAccessExpressionSyntax? access = FindLengthAccess(comparison);
        SemanticModel semanticModel = context.SemanticModel;

        if (access is null
            || comparison.SyntaxTree.Options is not CSharpParseOptions { LanguageVersion: >= LanguageVersion.CSharp11 }
            || comparison.ContainsDiagnostics
            || comparison.ContainsDirectives
            || semanticModel.GetOperation(comparison, cancellationToken) is not IBinaryOperation { OperatorMethod: null, IsLifted: false } operation
            || semanticModel.GetSymbolInfo(access, cancellationToken).Symbol is not IPropertySymbol { Type.SpecialType: SpecialType.System_Int32, IsStatic: false } lengthProperty)
        {
            return null;
        }

        ExpressionSyntax receiver = access.Expression;
        TypeInfo receiverInfo = semanticModel.GetTypeInfo(receiver, cancellationToken);

        if (receiverInfo.Type is null or { TypeKind: TypeKind.Error or TypeKind.Dynamic }
            || receiverInfo.Type.SpecialType is SpecialType.System_String
            || receiverInfo.Type.IsValueType is false && receiverInfo.Nullability.FlowState is not NullableFlowState.NotNull
            || receiverInfo.Type is ITypeParameterSymbol { IsValueType: false }
            || IsInExpressionTree(operation, semanticModel.Compilation)
            || receiver.DescendantNodesAndSelf().Any(static node => node.IsKind(SyntaxKind.SuppressNullableWarningExpression)))
        {
            return null;
        }

        // The fix discards the Length access and comparison tokens. Preserve comments by leaving those cases alone.
        if (comparison.DescendantTrivia()
            .Any(trivia => comparison.Span.Contains(trivia.Span)
                           && receiver.Span.Contains(trivia.Span) is false
                           && trivia.Kind() is not (SyntaxKind.WhitespaceTrivia or SyntaxKind.EndOfLineTrivia)))
        {
            return null;
        }

        if (receiverInfo.Type is IArrayTypeSymbol array)
            return array.IsSZArray ? Diagnostic.Create(Descriptor, comparison.GetLocation()) : null;

        // For custom collection shapes, verify the compiler binds the list pattern to the same length property.
        SyntaxTree originalTree = comparison.SyntaxTree;
        var annotation = new SyntaxAnnotation();
        SyntaxNode root = originalTree.GetRoot(cancellationToken);
        SyntaxNode newRoot = root.ReplaceNode(comparison, ParenthesizedExpression(CreatePattern(receiver)).WithAdditionalAnnotations(annotation));
        SyntaxTree newTree = originalTree.WithRootAndOptions(newRoot, originalTree.Options);
        Compilation compilation = semanticModel.Compilation.ReplaceSyntaxTree(originalTree, newTree);
        SemanticModel newModel = compilation.GetSemanticModel(newTree);
        SyntaxNode replacement = newTree.GetRoot(cancellationToken).GetAnnotatedNodes(annotation).Single();

        if (newModel.GetDiagnostics(replacement.Span, cancellationToken).Any(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error))
            return null;

        var replacementExpression = (ParenthesizedExpressionSyntax)replacement;
        var patternExpression = (IsPatternExpressionSyntax)replacementExpression.Expression;
        PatternSyntax listPattern = patternExpression.Pattern;

        if (newModel.GetOperation(listPattern, cancellationToken) is not IListPatternOperation { LengthSymbol: IPropertySymbol patternLength }
            || lengthProperty.OriginalDefinition.GetDocumentationCommentId() is not { } lengthId
            || lengthId != patternLength.OriginalDefinition.GetDocumentationCommentId())
        {
            return null;
        }

        return Diagnostic.Create(Descriptor, comparison.GetLocation());
    }

    private static bool IsInExpressionTree(IOperation comparison, Compilation compilation)
    {
        INamedTypeSymbol? expressionTreeType = compilation.GetTypeByMetadataName("System.Linq.Expressions.Expression`1");

        for (IOperation? operation = comparison.Parent; operation is not null; operation = operation.Parent)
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
