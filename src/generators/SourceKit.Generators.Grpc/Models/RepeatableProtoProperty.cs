using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SourceKit.Extensions;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace SourceKit.Generators.Grpc.Models;

public sealed record RepeatableProtoProperty(
    string Name,
    int Ordinal,
    INamedTypeSymbol ElementType) : ProtoProperty(Name, Ordinal)
{
    public override TypeSyntax GetTypeName()
    {
        TypeArgumentListSyntax typeArguments = TypeArgumentList(SingletonSeparatedList(
            ElementType.ToNameSyntax(includeGlobal: true)));

        return GenericName(Identifier("IEnumerable"), typeArguments);
    }

    public override StatementSyntax GetAssignment(IdentifierNameSyntax parameterName)
    {
        MemberAccessExpressionSyntax memberAccess = MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
            IdentifierName(Name),
            IdentifierName("Add"));

        InvocationExpressionSyntax invocation = InvocationExpression(memberAccess)
            .AddArgumentListArguments(Argument(parameterName.EscapeKeyword()));

        return ExpressionStatement(invocation);
    }
}
