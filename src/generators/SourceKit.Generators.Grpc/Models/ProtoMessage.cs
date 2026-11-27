using System.Collections.Immutable;
using Humanizer;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SourceKit.Extensions;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace SourceKit.Generators.Grpc.Models;

public record ProtoMessage(
    INamedTypeSymbol Type,
    ImmutableArray<ProtoProperty> Properties,
    ImmutableArray<ProtoMessage> NestedMessages)
{
    public TypeDeclarationSyntax GenerateMessageType()
    {
        SyntaxTokenList modifiers = TokenList
        (
            Type.DeclaredAccessibility
                .ToSyntaxTokenList()
                .Append(Token(SyntaxKind.PartialKeyword))
        );

        TypeDeclarationSyntax declaration = Type.ToSyntax().WithModifiers(modifiers);

        ParameterSyntax[] parameters = GetParameters().ToArray();

        if (parameters is [])
            return declaration;

        ConstructorDeclarationSyntax constructor = ConstructorDeclaration(Identifier(Type.Name))
            .AddModifiers(Token(SyntaxKind.PublicKeyword))
            .AddParameterListParameters(parameters)
            .AddBodyStatements(GetAssignments().ToArray());

        declaration = declaration.AddMembers(constructor);

        if (NestedMessages is [])
            return declaration;

        ClassDeclarationSyntax typesDeclaration = ClassDeclaration("Types")
            .AddModifiers(
                Token(SyntaxKind.PublicKeyword),
                Token(SyntaxKind.StaticKeyword),
                Token(SyntaxKind.PartialKeyword));

        foreach (ProtoMessage nestedMessage in NestedMessages)
        {
            TypeDeclarationSyntax nestedDeclaration = nestedMessage.GenerateMessageType();
            typesDeclaration = typesDeclaration.AddMembers(nestedDeclaration);
        }

        return declaration.AddMembers(typesDeclaration);
    }

    private IEnumerable<ParameterSyntax> GetParameters()
    {
        foreach (ProtoProperty property in Properties.OrderBy(x => x.Ordinal))
        {
            TypeSyntax typeName = property.GetTypeName();

            yield return Parameter(GetParameterName(property.Name).Identifier)
                .WithType(typeName)
                .WithLeadingTrivia(ElasticCarriageReturnLineFeed);
        }
    }

    private IEnumerable<StatementSyntax> GetAssignments()
    {
        foreach (ProtoProperty property in Properties.OrderBy(x => x.Ordinal))
        {
            yield return property.GetAssignment(GetParameterName(property.Name));
        }
    }

    private static IdentifierNameSyntax GetParameterName(string propertyName)
        => IdentifierName(propertyName.Camelize()).EscapeKeyword();
}
