using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SourceKit.Extensions;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace SourceKit.Generators.Grpc.Models;

public record OneOfProtoProperty(
    string Name,
    INamedTypeSymbol Type,
    int Ordinal) : ValueProtoProperty(Name, Type, Ordinal)
{
    public StatementSyntax Assignment(IdentifierNameSyntax parameterName, ProtoProperty property)
    {
        IdentifierNameSyntax parameterNameSyntax = parameterName.EscapeKeyword();

        IsPatternExpressionSyntax condition = IsPatternExpression(
            parameterNameSyntax,
            UnaryPattern(ConstantPattern(LiteralExpression(SyntaxKind.NullLiteralExpression))));

        ExpressionSyntax value = Type.IsValueType
            ? MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression,
                parameterNameSyntax,
                IdentifierName("Value"))
            : parameterName;

        ExpressionStatementSyntax statement = ExpressionStatement(AssignmentExpression(
            SyntaxKind.SimpleAssignmentExpression,
            IdentifierName(property.Name),
            value));

        return IfStatement(condition, Block(statement));
    }
}
