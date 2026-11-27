using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SourceKit.Extensions;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace SourceKit.Generators.Grpc.Models;

public record ValueProtoProperty(string Name, INamedTypeSymbol Type, int Ordinal) : ProtoProperty(Name, Ordinal)
{
    public override TypeSyntax GetTypeName()
    {
        return Type.ToNameSyntax(includeGlobal: true);
    }

    public override StatementSyntax GetAssignment(IdentifierNameSyntax parameterName)
    {
        return ExpressionStatement(AssignmentExpression(
            SyntaxKind.SimpleAssignmentExpression,
            IdentifierName(Name),
            parameterName.EscapeKeyword()));
    }
}
