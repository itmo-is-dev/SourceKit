using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Simplification;
using LinqEnumerable = System.Linq.Enumerable;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace SourceKit.Analyzers.Enumerable;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(DoNotUseArrayStaticMethodsWhereLinqIsApplicableCodeFixProvider))]
public sealed class DoNotUseArrayStaticMethodsWhereLinqIsApplicableCodeFixProvider : CodeFixProvider
{
    private const string Title = "Replace with LINQ";
    private const string LinqNamespace = "System.Linq";
    private const string EnumerableName = "System.Linq.Enumerable";

    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [DoNotUseArrayStaticMethodsWhereLinqIsApplicable.DiagnosticId];

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        Document document = context.Document;
        CancellationToken cancellationToken = context.CancellationToken;
        if (await document.GetSyntaxRootAsync(cancellationToken) is not CompilationUnitSyntax root
            || await document.GetSemanticModelAsync(cancellationToken) is not { } semanticModel)
        {
            return;
        }

        foreach (Diagnostic diagnostic in context.Diagnostics)
        {
            if (root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true) is not InvocationExpressionSyntax invocation
                || invocation.ContainsDirectives
                || semanticModel.GetOperation(invocation, cancellationToken) is not IInvocationOperation operation
                || DoNotUseArrayStaticMethodsWhereLinqIsApplicable.IsCoveredArrayMethod(operation.TargetMethod) is false
                || operation.Arguments is not [{ Parameter.Ordinal: 0 }, { Parameter.Ordinal: 1 }]
                || invocation.ArgumentList.Arguments is not [var array, var callback]
                || HasUnpreservedTrivia(invocation, array.Expression, callback.Expression)
                || MayOverwriteMatchedElement(operation.TargetMethod, callback.Expression))
            {
                continue;
            }

            TypeInfo arrayType = semanticModel.GetTypeInfo(array.Expression, cancellationToken);
            if (arrayType.Type is not (null or IArrayTypeSymbol))
                continue;

            ExpressionSyntax? queryArgument = FindQueryArgument(
                callback.Expression, operation.TargetMethod.Parameters[1].Type, semanticModel, cancellationToken);

            if (queryArgument is null)
                continue;

            ExpressionSyntax source = arrayType.Type is null
                ? CastExpression(
                    ParseTypeName(operation.TargetMethod.Parameters[0].Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)),
                    Parenthesize(array.Expression.WithoutTrivia())).WithTriviaFrom(array.Expression)
                : array.Expression;

            Document? changedDocument = await FindReplacementAsync(
                document, root, invocation, operation.TargetMethod, source, queryArgument, cancellationToken);

            if (changedDocument is null)
                continue;

            var action = CodeAction.Create(Title, _ => Task.FromResult(changedDocument), nameof(DoNotUseArrayStaticMethodsWhereLinqIsApplicableCodeFixProvider));
            context.RegisterCodeFix(action, diagnostic);
        }
    }

    private static bool HasUnpreservedTrivia(InvocationExpressionSyntax invocation, ExpressionSyntax array, ExpressionSyntax callback)
    {
        return invocation.DescendantTrivia().Any(trivia => invocation.Span.Contains(trivia.Span)
            && array.FullSpan.Contains(trivia.Span) is false
            && callback.FullSpan.Contains(trivia.Span) is false
            && trivia.Kind() is not (SyntaxKind.WhitespaceTrivia or SyntaxKind.EndOfLineTrivia));
    }

    private static bool MayOverwriteMatchedElement(IMethodSymbol method, ExpressionSyntax callback)
    {
        if (method.Name is not (nameof(Array.Find) or nameof(Array.FindLast) or nameof(Array.FindAll)))
            return false;

        // The Array methods can reread a matching slot after the predicate runs.
        return callback.DescendantNodes().Any(static node => node switch
        {
            AssignmentExpressionSyntax { Left: ElementAccessExpressionSyntax } => true,
            PrefixUnaryExpressionSyntax { Operand: ElementAccessExpressionSyntax } prefix =>
                prefix.Kind() is SyntaxKind.PreIncrementExpression or SyntaxKind.PreDecrementExpression,
            PostfixUnaryExpressionSyntax { Operand: ElementAccessExpressionSyntax } postfix =>
                postfix.Kind() is SyntaxKind.PostIncrementExpression or SyntaxKind.PostDecrementExpression,
            _ => false,
        });
    }

    private static ExpressionSyntax? FindQueryArgument(
        ExpressionSyntax callback,
        ITypeSymbol parameterType,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        TypeInfo typeInfo = semanticModel.GetTypeInfo(callback, cancellationToken);
        if (typeInfo.Type is null)
            return callback;

        if ((semanticModel.GetNullableContext(callback.SpanStart) & NullableContext.WarningsEnabled) is 0
            || typeInfo.Nullability.FlowState is not NullableFlowState.NotNull
            || SymbolEqualityComparer.Default.Equals(typeInfo.Type.OriginalDefinition, parameterType.OriginalDefinition) is false)
        {
            return null;
        }

        return MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression, Parenthesize(callback), IdentifierName("Invoke"));
    }

    private static async Task<Document?> FindReplacementAsync(
        Document document,
        CompilationUnitSyntax root,
        InvocationExpressionSyntax invocation,
        IMethodSymbol originalMethod,
        ExpressionSyntax source,
        ExpressionSyntax queryArgument,
        CancellationToken cancellationToken)
    {
        string methodName = originalMethod.Name switch
        {
            nameof(Array.ConvertAll) => nameof(LinqEnumerable.Select),
            nameof(Array.Exists) => nameof(LinqEnumerable.Any),
            nameof(Array.TrueForAll) => nameof(LinqEnumerable.All),
            nameof(Array.Find) => nameof(LinqEnumerable.FirstOrDefault),
            nameof(Array.FindLast) => nameof(LinqEnumerable.LastOrDefault),
            nameof(Array.FindAll) => nameof(LinqEnumerable.Where),
            _ => throw new ArgumentOutOfRangeException(nameof(originalMethod)),
        };

        bool requiresArray = methodName is nameof(LinqEnumerable.Select) or nameof(LinqEnumerable.Where);
        SimpleNameSyntax? originalName = invocation.Expression switch
        {
            MemberAccessExpressionSyntax memberAccess => memberAccess.Name,
            SimpleNameSyntax name => name,
            _ => null,
        };

        SimpleNameSyntax queryName = originalName is GenericNameSyntax genericName
            ? genericName.WithIdentifier(Identifier(methodName))
            : IdentifierName(methodName);

        var queryAnnotation = new SyntaxAnnotation();
        var resultAnnotation = new SyntaxAnnotation();
        InvocationExpressionSyntax query = InvocationExpression(
                MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression, Parenthesize(source), queryName),
                ArgumentList(SingletonSeparatedList(Argument(queryArgument))))
            .WithAdditionalAnnotations(queryAnnotation);

        InvocationExpressionSyntax result = requiresArray
            ? InvocationExpression(MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression, query, IdentifierName(nameof(LinqEnumerable.ToArray))))
            : query;

        CompilationUnitSyntax fluentRoot = root.ReplaceNode(invocation, Annotate(result));
        Document fluentDocument = document.WithSyntaxRoot(fluentRoot);
        if (await BindsToLinqAsync(fluentDocument, originalMethod, queryAnnotation, resultAnnotation, cancellationToken))
            return fluentDocument;

        if (root.Usings.Any(static directive => directive.Name?.ToString() is LinqNamespace
                && directive.Alias is null && directive.StaticKeyword.IsKind(SyntaxKind.None)) is false)
        {
            UsingDirectiveSyntax linqImport = UsingDirective(ParseName(LinqNamespace)).WithAdditionalAnnotations(Formatter.Annotation);
            Document importedDocument = document.WithSyntaxRoot(fluentRoot.AddUsings(linqImport));
            if (await BindsToLinqAsync(importedDocument, originalMethod, queryAnnotation, resultAnnotation, cancellationToken))
                return importedDocument;
        }

        GenericNameSyntax explicitQuery = GenericName(Identifier(methodName), TypeArgumentList(SeparatedList(originalMethod.TypeArguments
            .Select(static type => ParseTypeName(type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))))));

        query = InvocationExpression(
                QualifiedLinqMethod(explicitQuery), ArgumentList(SeparatedList([Argument(source), Argument(queryArgument)])))
            .WithAdditionalAnnotations(queryAnnotation);

        result = requiresArray
            ? InvocationExpression(QualifiedLinqMethod(IdentifierName(nameof(LinqEnumerable.ToArray))), ArgumentList(SingletonSeparatedList(Argument(query))))
            : query;

        Document qualifiedDocument = document.WithSyntaxRoot(root.ReplaceNode(invocation, Annotate(result)));

        return await BindsToLinqAsync(qualifiedDocument, originalMethod, queryAnnotation, resultAnnotation, cancellationToken)
            ? qualifiedDocument
            : null;

        InvocationExpressionSyntax Annotate(InvocationExpressionSyntax replacement)
        {
            return replacement
                .WithLeadingTrivia(invocation.GetLeadingTrivia().AddRange(replacement.GetLeadingTrivia()))
                .WithTrailingTrivia(invocation.GetTrailingTrivia())
                .WithAdditionalAnnotations(resultAnnotation, Formatter.Annotation);
        }
    }

    private static async Task<bool> BindsToLinqAsync(
        Document document,
        IMethodSymbol originalMethod,
        SyntaxAnnotation queryAnnotation,
        SyntaxAnnotation resultAnnotation,
        CancellationToken cancellationToken)
    {
        SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken);
        SemanticModel? model = await document.GetSemanticModelAsync(cancellationToken);
        if (root is null
            || model?.Compilation.GetTypeByMetadataName(EnumerableName) is not { } enumerable
            || model.Compilation.GetTypeByMetadataName("System.Func`2") is not { } unaryFunc
            || model.GetSymbolInfo(root.GetAnnotatedNodes(queryAnnotation).Single(), cancellationToken).Symbol is not IMethodSymbol query
            || model.GetSymbolInfo(root.GetAnnotatedNodes(resultAnnotation).Single(), cancellationToken).Symbol is not IMethodSymbol result)
        {
            return false;
        }

        IMethodSymbol definition = (query.ReducedFrom ?? query).OriginalDefinition;

        return SymbolEqualityComparer.Default.Equals(query.ContainingType, enumerable)
            && SymbolEqualityComparer.Default.Equals(result.ContainingType, enumerable)
            && definition.Parameters is [_, { Type: var callbackType }]
            && SymbolEqualityComparer.Default.Equals(callbackType.OriginalDefinition, unaryFunc)
            && query.TypeArguments.Select(static type => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
                .SequenceEqual(originalMethod.TypeArguments.Select(static type => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)));
    }

    private static MemberAccessExpressionSyntax QualifiedLinqMethod(SimpleNameSyntax method)
    {
        return MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression, ParseExpression("global::" + EnumerableName), method);
    }

    private static ParenthesizedExpressionSyntax Parenthesize(ExpressionSyntax expression)
    {
        return ParenthesizedExpression(expression.WithoutTrivia())
            .WithTriviaFrom(expression)
            .WithAdditionalAnnotations(Simplifier.Annotation);
    }
}
