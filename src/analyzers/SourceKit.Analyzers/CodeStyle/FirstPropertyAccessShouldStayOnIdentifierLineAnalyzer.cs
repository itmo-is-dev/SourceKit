using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace SourceKit.Analyzers.CodeStyle;

[Generator]
public sealed class FirstPropertyAccessShouldStayOnIdentifierLineAnalyzer : IIncrementalGenerator
{
    public const string DiagnosticId = "SK1603";

    public static readonly DiagnosticDescriptor Descriptor = new(
        id: DiagnosticId,
        title: "Consecutive property accesses should stay on the identifier line",
        messageFormat: "Keep the property chain on the same line as the identifier",
        category: "Style",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<Diagnostic> diagnostics = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax },
                AnalyzeExpression)
            .Where(static diagnostic => diagnostic is not null)
            .Select(static (diagnostic, _) => diagnostic!)
            .WhereNotInGeneratedFile(static diagnostic => diagnostic.Location.SourceTree!);

        context.RegisterSourceOutput(
            diagnostics,
            static (context, diagnostic) => context.ReportDiagnostic(diagnostic));
    }

    internal static bool HasSeparatedPropertyAccess(MemberAccessExpressionSyntax access, TextLineCollection lines)
    {
        if (access.Name is not IdentifierNameSyntax name
            || access.IsKind(SyntaxKind.SimpleMemberAccessExpression) is false
            || access.ContainsDiagnostics || access.ContainsDirectives)
        {
            return false;
        }

        if (lines.IndexOf(access.Expression.Span.End - 1) == lines.IndexOf(name.SpanStart))
            return false;

        SyntaxToken dot = access.OperatorToken;

        return ContainsOnlyWhitespace(access.Expression.GetTrailingTrivia())
               && ContainsOnlyWhitespace(dot.LeadingTrivia)
               && ContainsOnlyWhitespace(dot.TrailingTrivia)
               && ContainsOnlyWhitespace(name.GetLeadingTrivia());
    }

    private static Diagnostic? AnalyzeExpression(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var first = (MemberAccessExpressionSyntax)context.Node;
        TextLineCollection lines = first.SyntaxTree.GetText(cancellationToken).Lines;
        MemberAccessExpressionSyntax last = first;

        while (last.Parent is MemberAccessExpressionSyntax next)
            last = next;

        if (lines.IndexOf(first.SpanStart) == lines.IndexOf(last.Name.SpanStart))
            return null;

        Location? firstBreak = null;
        List<Location>? additionalBreaks = null;

        for (MemberAccessExpressionSyntax? access = first; access is not null; access = access.Parent as MemberAccessExpressionSyntax)
        {
            if (context.SemanticModel.GetSymbolInfo(access, cancellationToken).Symbol is not IPropertySymbol)
                break;

            if (HasSeparatedPropertyAccess(access, lines) is false)
                continue;

            if (firstBreak is null)
                firstBreak = access.OperatorToken.GetLocation();
            else
                (additionalBreaks ??= []).Add(access.OperatorToken.GetLocation());
        }

        return firstBreak is null ? null : Diagnostic.Create(Descriptor, firstBreak, additionalLocations: additionalBreaks);
    }

    private static bool ContainsOnlyWhitespace(SyntaxTriviaList triviaList)
    {
        foreach (SyntaxTrivia trivia in triviaList)
        {
            if (trivia.Kind() is not (SyntaxKind.WhitespaceTrivia or SyntaxKind.EndOfLineTrivia))
                return false;
        }

        return true;
    }
}
