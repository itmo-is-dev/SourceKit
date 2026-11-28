using SourceKit.Analyzers.CodeStyle;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.CodeStyle;

public sealed class SeparateMultilineCodeBlocksCodeFixTests
    : CodeFixTestBase<MultilineCodeBlocksShouldBeSeparatedAnalyzer, SeparateMultilineCodeBlocksCodeFixProvider>
{
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public async Task ShouldInsertBlankLinesAroundMultilineStatementAndKeepCommentWithFollowingStatement(string lineEnding)
    {
        var sourceFile = SourceFile.CSharp("""
            public class Program
            {
                public void Run(bool ready)
                {
                    Tick();
                    if (ready)
                    {
                        Tick();
                    }
                    // Always finish with one more tick.
                    Tick();
                }

                private static void Tick() { }
            }
            """);

        var fixedSourceFile = SourceFile.CSharp("""
            public class Program
            {
                public void Run(bool ready)
                {
                    Tick();

                    if (ready)
                    {
                        Tick();
                    }

                    // Always finish with one more tick.
                    Tick();
                }

                private static void Tick() { }
            }
            """);

        await CodeFixTest
            .WithSource(sourceFile with { Content = sourceFile.Content.ReplaceLineEndings(lineEnding) })
            .WithFixedSource(fixedSourceFile with { Content = fixedSourceFile.Content.ReplaceLineEndings(lineEnding) })
            .WithExpectedDiagnostic(Diagnostic(MultilineCodeBlocksShouldBeSeparatedAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 6, startColumn: 9, endLine: 6, endColumn: 11))
            .WithExpectedDiagnostic(Diagnostic(MultilineCodeBlocksShouldBeSeparatedAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 11, startColumn: 9, endLine: 11, endColumn: 13))
            .WithIterationNumber(1)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldSeparateAndIndentStatementsThatShareALine()
    {
        var sourceFile = SourceFile.CSharp("""
            public class Program
            {
                public void Run(bool ready)
                {
                    Tick(); if (ready)
                    {
                        Tick();
                    } Tick();
                }

                private static void Tick() { }
            }
            """);

        var fixedSourceFile = SourceFile.CSharp("""
            public class Program
            {
                public void Run(bool ready)
                {
                    Tick();

                    if (ready)
                    {
                        Tick();
                    }

                    Tick();
                }

                private static void Tick() { }
            }
            """);

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedSourceFile)
            .WithExpectedDiagnostic(Diagnostic(MultilineCodeBlocksShouldBeSeparatedAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 5, startColumn: 17, endLine: 5, endColumn: 19))
            .WithExpectedDiagnostic(Diagnostic(MultilineCodeBlocksShouldBeSeparatedAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 8, startColumn: 11, endLine: 8, endColumn: 15))
            .WithIterationNumber(1)
            .Build()
            .RunAsync();
    }
}
