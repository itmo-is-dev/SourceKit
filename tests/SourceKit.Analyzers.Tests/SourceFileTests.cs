using FluentAssertions;
using SourceKit.Tests.Common;

namespace SourceKit.Analyzers.Tests;

public class SourceFileTests
{
    [Theory]
    [InlineData("using System;\n\npublic class Program\n{\n}", "Program.cs")]
    [InlineData("namespace Test;\n\npublic class Model : IDisposable;", "Model.cs")]
    [InlineData("public partial record Model(int Value);", "Model.cs")]
    [InlineData("internal readonly record struct Model(int Value);", "Model.cs")]
    [InlineData("public record class Model;", "Model.cs")]
    [InlineData("public interface IModel<T>;", "IModel.cs")]
    [InlineData("namespace Test\r\n{\r\n    public struct Model;\r\n}", "Model.cs")]
    [InlineData("public record Other;", "Other.cs")]
    [InlineData("// No type declaration", "File.cs")]
    public void CSharp_ShouldInferFileName(string content, string expectedName)
    {
        // Arrange
        var sourceFile = SourceFile.CSharp(content);

        // Assert
        expectedName.Should().Be(sourceFile.Name);
        expectedName.Should().Be(sourceFile.FilePath);
    }
}
