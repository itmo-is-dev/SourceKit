using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SourceKit.Extensions;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace SourceKit.Generators.Grpc.Models;

public sealed record MapProtoProperty(
    string Name,
    int Ordinal,
    INamedTypeSymbol Key,
    INamedTypeSymbol Value) : ProtoProperty(Name, Ordinal)
{
    public override TypeSyntax GetTypeName()
    {
        TypeArgumentListSyntax typeArguments = TypeArgumentList(SeparatedList(
        [
            Key.ToNameSyntax(includeGlobal: true),
            Value.ToNameSyntax(includeGlobal: true),
        ]));

        GenericNameSyntax keyValuePair = GenericName(Identifier("KeyValuePair"), typeArguments);

        return GenericName(
            Identifier("IEnumerable"),
            TypeArgumentList(SeparatedList<TypeSyntax>([keyValuePair])));
    }

    public override StatementSyntax GetAssignment(IdentifierNameSyntax parameterName)
    {
        const string itemName = "item";

        TypeArgumentListSyntax typeArguments = TypeArgumentList(SeparatedList<TypeSyntax>(new[]
        {
            Key.ToTypeArgumentSyntax(includeGlobal: true),
            Value.ToTypeArgumentSyntax(includeGlobal: true),
        }));

        GenericNameSyntax keyValuePair = GenericName(Identifier("KeyValuePair"), typeArguments);

        InvocationExpressionSyntax addMethod = InvocationExpression(MemberAccessExpression(
            SyntaxKind.SimpleMemberAccessExpression,
            IdentifierName(Name),
            IdentifierName("Add")));

        ArgumentSyntax key = Argument(MemberAccessExpression(
            SyntaxKind.SimpleMemberAccessExpression,
            IdentifierName(itemName),
            IdentifierName("Key")));

        ArgumentSyntax value = Argument(MemberAccessExpression(
            SyntaxKind.SimpleMemberAccessExpression,
            IdentifierName(itemName),
            IdentifierName("Value")));

        BlockSyntax body = Block(SeparatedList<StatementSyntax>(
        [
            ExpressionStatement(addMethod.AddArgumentListArguments(key, value)),
        ]));

        return ForEachStatement(
            keyValuePair,
            Identifier(itemName),
            parameterName.EscapeKeyword(),
            body);
    }
}
