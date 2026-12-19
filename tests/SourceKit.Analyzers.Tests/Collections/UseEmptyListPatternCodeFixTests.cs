using SourceKit.Analyzers.Collections;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.Collections;

public sealed class UseEmptyListPatternCodeFixTests
    : CodeFixTestBase<UseEmptyListPatternAnalyzer, UseEmptyListPatternCodeFixProvider>
{
    [Fact]
    public async Task CodeFix_ShouldReplaceOnlyArrayChecks_WhenSourceIncludesStringChecks()
    {
        // Arrange
        var source = SourceFile.CSharp("""
            public class Program
            {
                public bool Check(int[] values) => {|#0:values.Length == 0|};
                public bool CheckText(string text) => text.Length == 0;
                public bool CheckCharacters(char[] characters) => {|#1:0 == characters.Length|};
                public bool CheckTextReversed(string text) => 0 == text.Length;
            }
            """);

        var fixedSource = SourceFile.CSharp("""
            public class Program
            {
                public bool Check(int[] values) => values is [];
                public bool CheckText(string text) => text.Length == 0;
                public bool CheckCharacters(char[] characters) => characters is [];
                public bool CheckTextReversed(string text) => 0 == text.Length;
            }
            """);

        // Act & Assert
        await CodeFixTest
            .WithSource(source)
            .WithFixedSource(fixedSource)
            .WithExpectedDiagnostic(Diagnostic(UseEmptyListPatternAnalyzer.Descriptor).WithLocation(0))
            .WithExpectedDiagnostic(Diagnostic(UseEmptyListPatternAnalyzer.Descriptor).WithLocation(1))
            .WithIterationNumber(1)
            .Build()
            .RunAsync();
    }
}
