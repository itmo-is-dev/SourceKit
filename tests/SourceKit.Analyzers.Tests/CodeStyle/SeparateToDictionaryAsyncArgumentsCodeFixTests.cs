using SourceKit.Analyzers.CodeStyle;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.CodeStyle;

public sealed class SeparateToDictionaryAsyncArgumentsCodeFixTests
    : CodeFixTestBase<ToDictionaryAsyncArgumentsShouldBeOnSeparateLinesAnalyzer, SeparateToDictionaryAsyncArgumentsCodeFixProvider>
{
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public async Task ShouldSeparateArgumentsAndPreserveFluentChainCommentsAndMultilineLambda(string lineEnding)
    {
        var source = SourceFile.CSharp("""
            using System.Linq;
            using System.Threading;

            public class Program
            {
                public void Run(int[] source, CancellationToken token)
                {
                    _ = source.Where(x => x > 0)
                        .ToDictionaryAsync(x => x, /* Value. */ x => x, token);

                    _ = source.ToDictionaryAsync(
                        x => x,
                        x =>
                        {
                            return x + 1;
                        }, token); // Preserve this comment.
                }
            }
            """.ReplaceLineEndings(lineEnding));

        var fixedSource = SourceFile.CSharp("""
            using System.Linq;
            using System.Threading;

            public class Program
            {
                public void Run(int[] source, CancellationToken token)
                {
                    _ = source.Where(x => x > 0)
                        .ToDictionaryAsync(
                            x => x,
                            /* Value. */ x => x,
                            token);

                    _ = source.ToDictionaryAsync(
                        x => x,
                        x =>
                        {
                            return x + 1;
                        },
                        token); // Preserve this comment.
                }
            }
            """.ReplaceLineEndings(lineEnding));

        SourceFile extensions = ToDictionaryAsyncArgumentsShouldBeOnSeparateLinesAnalyzerTests.GetExtensions();

        await CodeFixTest
            .WithSource(extensions)
            .WithSource(source)
            .WithFixedSource(extensions)
            .WithFixedSource(fixedSource)
            .WithExpectedDiagnostic(Diagnostic(ToDictionaryAsyncArgumentsShouldBeOnSeparateLinesAnalyzer.Descriptor)
                .WithSpan(source.FilePath, startLine: 9, startColumn: 31, endLine: 9, endColumn: 32))
            .WithExpectedDiagnostic(Diagnostic(ToDictionaryAsyncArgumentsShouldBeOnSeparateLinesAnalyzer.Descriptor)
                .WithSpan(source.FilePath, startLine: 11, startColumn: 37, endLine: 11, endColumn: 38))
            .WithIterationNumber(1)
            .Build()
            .RunAsync();
    }
}
