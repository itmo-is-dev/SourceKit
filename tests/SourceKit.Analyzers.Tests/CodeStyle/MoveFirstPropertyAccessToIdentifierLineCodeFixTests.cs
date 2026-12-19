using SourceKit.Analyzers.CodeStyle;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.CodeStyle;

public sealed class MoveFirstPropertyAccessToIdentifierLineCodeFixTests
    : CodeFixTestBase<FirstPropertyAccessShouldStayOnIdentifierLineAnalyzer, MoveFirstPropertyAccessToIdentifierLineCodeFixProvider>
{
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public async Task CodeFix_ShouldJoinConsecutiveProperties_WhenChainContainsMultipleLineBreaks(string lineEnding)
    {
        var sourceFile = SourceFile.CSharp("""
            public class Program
            {
                public string Value => "";

                public int GetLength(Program program)
                {
                    _ = program
                        . Value; // Preserve this comment.

                    _ = program.Value
                        .Length;

                    return program.
                        Value
                        .Length
                        .ToString()
                        .Length;
                }
            }
            """.ReplaceLineEndings(lineEnding));

        var fixedSourceFile = SourceFile.CSharp("""
            public class Program
            {
                public string Value => "";

                public int GetLength(Program program)
                {
                    _ = program.Value; // Preserve this comment.

                    _ = program.Value.Length;

                    return program.Value.Length
                        .ToString()
                        .Length;
                }
            }
            """.ReplaceLineEndings(lineEnding));

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedSourceFile)
            .WithExpectedDiagnostic(Diagnostic(FirstPropertyAccessShouldStayOnIdentifierLineAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 8, startColumn: 13, endLine: 8, endColumn: 14))
            .WithExpectedDiagnostic(Diagnostic(FirstPropertyAccessShouldStayOnIdentifierLineAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 11, startColumn: 13, endLine: 11, endColumn: 14))
            .WithExpectedDiagnostic(Diagnostic(FirstPropertyAccessShouldStayOnIdentifierLineAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 13, startColumn: 23, endLine: 13, endColumn: 24)
                .WithSpan(sourceFile.FilePath, startLine: 15, startColumn: 13, endLine: 15, endColumn: 14))
            .WithIterationNumber(1)
            .Build()
            .RunAsync();
    }
}
