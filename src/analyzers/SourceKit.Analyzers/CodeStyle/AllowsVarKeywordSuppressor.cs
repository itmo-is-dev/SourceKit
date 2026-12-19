using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using SourceKit.Analyzers.Annotations.CodeStyle;
using SourceKit.Extensions;

namespace SourceKit.Analyzers.CodeStyle;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AllowsVarKeywordSuppressor : DiagnosticSuppressor
{
    private const string AttributeMetadataName =
        $"SourceKit.Analyzers.Annotations.CodeStyle.{nameof(AllowsVarKeywordAttribute)}";

    private static readonly SuppressionDescriptor Descriptor = new(
        id: "SKSP2002",
        suppressedDiagnosticId: "IDE0008",
        justification: "The inferred type or method return value allows the var keyword");

    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions { get; } = [Descriptor];

    public override void ReportSuppressions(SuppressionAnalysisContext context)
    {
        INamedTypeSymbol? attributeType = context.Compilation.GetTypeByMetadataName(AttributeMetadataName);

        if (attributeType is null)
            return;

        foreach (Diagnostic diagnostic in context.ReportedDiagnostics)
        {
            SyntaxTree? syntaxTree = diagnostic.Location.SourceTree;
            SyntaxNode? node = syntaxTree?.GetRoot(context.CancellationToken).FindNode(diagnostic.Location.SourceSpan);

            if (node is not TypeSyntax { IsVar: true } typeSyntax)
                continue;

            SemanticModel semanticModel = context.GetSemanticModel(typeSyntax.SyntaxTree);
            ITypeSymbol? type = semanticModel.GetTypeInfo(typeSyntax, context.CancellationToken).Type;

            while (type is INamedTypeSymbol { TypeArguments: [var underlyingType] } wrapper
                   && (wrapper.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T
                       || IsTask(wrapper, context.Compilation)))
            {
                type = underlyingType;
            }

            if (type is null || type.TypeKind is TypeKind.Error)
                continue;

            if (HasAnnotation(type.OriginalDefinition.GetAttributes(), attributeType)
                || FindInitializerMethod(typeSyntax, semanticModel, context.CancellationToken) is { } method
                && HasAnnotation(method.GetReturnTypeAttributes(), attributeType))
            {
                context.ReportSuppression(Suppression.Create(Descriptor, diagnostic));
            }
        }
    }

    private static bool HasAnnotation(ImmutableArray<AttributeData> attributes, INamedTypeSymbol attributeType)
    {
        foreach (AttributeData attribute in attributes)
        {
            if (attribute.IsAttribute(attributeType))
                return true;
        }

        return false;
    }

    private static IMethodSymbol? FindInitializerMethod(
        TypeSyntax typeSyntax,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        SyntaxNode? declaration = typeSyntax.Parent is RefTypeSyntax refType ? refType.Parent : typeSyntax.Parent;

        if (declaration is not VariableDeclarationSyntax { Variables: [{ Initializer: { } initializer }] }
            || semanticModel.GetOperation(initializer, cancellationToken) is not IVariableInitializerOperation operation)
        {
            return null;
        }

        IOperation value = operation.Value;

        if (value is IAwaitOperation awaited)
        {
            value = awaited.Operation;

            if (value is IInvocationOperation { TargetMethod.Name: "ConfigureAwait", Instance: { } instance } configureAwait
                && IsTask(configureAwait.TargetMethod.ContainingType, semanticModel.Compilation))
            {
                value = instance;
            }
        }

        while (value is IConditionalAccessOperation access)
            value = access.WhenNotNull;

        return (value as IInvocationOperation)?.TargetMethod.OriginalDefinition;
    }

    private static bool IsTask(INamedTypeSymbol type, Compilation compilation)
    {
        INamedTypeSymbol? definition = type.MetadataName switch
        {
            "Task`1" => compilation.GetTypeByMetadataName("System.Threading.Tasks.Task`1"),
            "ValueTask`1" => compilation.GetTypeByMetadataName("System.Threading.Tasks.ValueTask`1"),
            _ => null,
        };

        return SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, definition);
    }
}
