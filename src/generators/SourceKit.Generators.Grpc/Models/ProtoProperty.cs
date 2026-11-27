using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SourceKit.Generators.Grpc.Models;

public abstract record ProtoProperty(string Name, int Ordinal)
{
    public abstract TypeSyntax GetTypeName();

    public abstract StatementSyntax GetAssignment(IdentifierNameSyntax parameterName);
}
