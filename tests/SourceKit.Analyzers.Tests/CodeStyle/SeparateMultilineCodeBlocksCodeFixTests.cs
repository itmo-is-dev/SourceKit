using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using SourceKit.Analyzers.CodeStyle;

namespace SourceKit.Analyzers.Tests.CodeStyle;

public sealed class SeparateMultilineCodeBlocksCodeFixTests
{
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public async Task ShouldInsertBlankLinesAroundMultilineStatementAndKeepCommentWithFollowingStatement(string lineEnding)
    {
        const string source = """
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
            """;

        const string fixedSource = """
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
            """;

        var test = new CSharpCodeFixTest<MultilineCodeBlocksShouldBeSeparatedAnalyzer, SeparateMultilineCodeBlocksCodeFixProvider, DefaultVerifier>
        {
            TestCode = source.ReplaceLineEndings(lineEnding),
            FixedCode = fixedSource.ReplaceLineEndings(lineEnding),
            NumberOfIncrementalIterations = 1,
            NumberOfFixAllIterations = 1,
        };

        test.ExpectedDiagnostics.Add(new DiagnosticResult(MultilineCodeBlocksShouldBeSeparatedAnalyzer.Descriptor)
            .WithSpan(startLine: 6, startColumn: 9, endLine: 6, endColumn: 11)
            .WithSpan(startLine: 6, startColumn: 9, endLine: 6, endColumn: 11)
            .WithSpan(startLine: 11, startColumn: 9, endLine: 11, endColumn: 13));

        await test.RunAsync();
    }

    [Fact]
    public async Task ShouldSeparateAndIndentStatementsThatShareALine()
    {
        const string source = """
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
            """;

        const string fixedSource = """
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
            """;

        var test = new CSharpCodeFixTest<MultilineCodeBlocksShouldBeSeparatedAnalyzer, SeparateMultilineCodeBlocksCodeFixProvider, DefaultVerifier>
        {
            TestCode = source,
            FixedCode = fixedSource,
            NumberOfIncrementalIterations = 1,
            NumberOfFixAllIterations = 1,
        };

        test.ExpectedDiagnostics.Add(new DiagnosticResult(MultilineCodeBlocksShouldBeSeparatedAnalyzer.Descriptor)
            .WithSpan(startLine: 5, startColumn: 17, endLine: 5, endColumn: 19)
            .WithSpan(startLine: 5, startColumn: 17, endLine: 5, endColumn: 19)
            .WithSpan(startLine: 8, startColumn: 11, endLine: 8, endColumn: 15));

        await test.RunAsync();
    }

    [Fact]
    public async Task ShouldFixAllInOneSolutionPassAcrossProjects()
    {
        var test = new CSharpCodeFixTest<MultilineCodeBlocksShouldBeSeparatedAnalyzer, SeparateMultilineCodeBlocksCodeFixProvider, DefaultVerifier>
        {
            TestCode = """
                public class Program
                {
                    public int Run(bool first, bool second)
                    {
                        {|#0:if|} (first)
                            return 1;
                        {|#1:if|} (second)
                            return 2;
                        {|#2:return|} 3;
                    }
                }
                """,
            FixedCode = """
                public class Program
                {
                    public int Run(bool first, bool second)
                    {
                        if (first)
                            return 1;

                        if (second)
                            return 2;

                        return 3;
                    }
                }
                """,
            NumberOfFixAllIterations = 1,
            NumberOfFixAllInProjectIterations = 2,
            NumberOfFixAllInDocumentIterations = 2,
        };

        const string additionalProject = "Library";

        test.TestState.AdditionalProjects[additionalProject].Sources.Add("""
            public class Library
            {
                public int Run(bool ready)
                {
                    {|#3:if|} (ready)
                        return 1;
                    {|#4:return|} 2;
                }
            }
            """);

        test.FixedState.AdditionalProjects[additionalProject].Sources.Add("""
            public class Library
            {
                public int Run(bool ready)
                {
                    if (ready)
                        return 1;

                    return 2;
                }
            }
            """);

        var diagnostic = new DiagnosticResult(MultilineCodeBlocksShouldBeSeparatedAnalyzer.Descriptor);
        test.ExpectedDiagnostics.Add(diagnostic.WithLocation(0).WithLocation(1));
        test.ExpectedDiagnostics.Add(diagnostic.WithLocation(1).WithLocation(1).WithLocation(2));
        test.ExpectedDiagnostics.Add(diagnostic.WithLocation(3).WithLocation(4));

        await test.RunAsync();
    }
}
