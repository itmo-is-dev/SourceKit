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
    public override StatementSyntax GetAssignment(IdentifierNameSyntax parameterName)
    {
        IdentifierNameSyntax parameterNameSyntax = parameterName.EscapeKeyword();

        IsPatternExpressionSyntax condition = IsPatternExpression(
            parameterNameSyntax,
            UnaryPattern(ConstantPattern(LiteralExpression(SyntaxKind.NullLiteralExpression))));

        ExpressionSyntax value = Type.IsValueType
            ? MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                parameterNameSyntax,
                IdentifierName("Value"))
            : parameterNameSyntax;

        ExpressionStatementSyntax statement = ExpressionStatement(AssignmentExpression(
            SyntaxKind.SimpleAssignmentExpression,
            IdentifierName(Name),
            value));

        return IfStatement(condition, Block(SingletonList<StatementSyntax>(statement)));
    }
}
