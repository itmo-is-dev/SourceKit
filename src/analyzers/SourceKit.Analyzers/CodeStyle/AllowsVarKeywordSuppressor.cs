using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using SourceKit.Analyzers.Annotations.CodeStyle;

namespace SourceKit.Analyzers.CodeStyle;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AllowsVarKeywordSuppressor : DiagnosticSuppressor
{
    private const string AttributeMetadataName =
        $"SourceKit.Analyzers.Annotations.CodeStyle.{nameof(AllowsVarKeywordAttribute)}";

    private static readonly SuppressionDescriptor Descriptor = new(
        id: "SKSP2002",
        suppressedDiagnosticId: "IDE0008",
        justification: "The inferred variable type allows the var keyword");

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

            if (type?.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T
                && type is INamedTypeSymbol { TypeArguments: [var underlyingType] })
            {
                type = underlyingType;
            }

            if (type is null || type.TypeKind is TypeKind.Error)
                continue;

            foreach (AttributeData attribute in type.OriginalDefinition.GetAttributes())
            {
                if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, attributeType) is false)
                    continue;

                context.ReportSuppression(Suppression.Create(Descriptor, diagnostic));
                break;
            }
        }
    }
}
