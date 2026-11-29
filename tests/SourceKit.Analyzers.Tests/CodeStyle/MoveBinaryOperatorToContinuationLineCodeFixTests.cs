using SourceKit.Analyzers.CodeStyle;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.CodeStyle;

public sealed class MoveBinaryOperatorToContinuationLineCodeFixTests
    : CodeFixTestBase<BinaryOperatorsShouldLeadContinuationLinesAnalyzer, MoveBinaryOperatorToContinuationLineCodeFixProvider>
{
    [Fact]
    public async Task ShouldMoveOperatorsToContinuationLinesAndPreserveComment()
    {
        var sourceFile = SourceFile.CSharp("""
            public class Program
            {
                public bool Check(bool first, bool second)
                {
                    if (first && // Both flags are required.
                        second)
                    {
                        return true;
                    }

                    if (first |
                        second)
                    {
                        return true;
                    }

                    return false;
                }
            }
            """);

        var fixedSourceFile = SourceFile.CSharp("""
            public class Program
            {
                public bool Check(bool first, bool second)
                {
                    if (first // Both flags are required.
                        && second)
                    {
                        return true;
                    }

                    if (first
                        | second)
                    {
                        return true;
                    }

                    return false;
                }
            }
            """);

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedSourceFile)
            .WithExpectedDiagnostic(Diagnostic(BinaryOperatorsShouldLeadContinuationLinesAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 5, startColumn: 19, endLine: 5, endColumn: 21))
            .WithExpectedDiagnostic(Diagnostic(BinaryOperatorsShouldLeadContinuationLinesAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 11, startColumn: 19, endLine: 11, endColumn: 20))
            .WithIterationNumber(1)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldMoveOperatorsInInitializerAndReturnExpression()
    {
        var sourceFile = SourceFile.CSharp("""
            public class Program
            {
                public bool Check(bool first, bool second, bool third)
                {
                    var required = first &&
                        second;

                    return required |
                        third;
                }
            }
            """);

        var fixedSourceFile = SourceFile.CSharp("""
            public class Program
            {
                public bool Check(bool first, bool second, bool third)
                {
                    var required = first
                        && second;

                    return required
                        | third;
                }
            }
            """);

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedSourceFile)
            .WithExpectedDiagnostic(Diagnostic(BinaryOperatorsShouldLeadContinuationLinesAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 5, startColumn: 30, endLine: 5, endColumn: 32))
            .WithExpectedDiagnostic(Diagnostic(BinaryOperatorsShouldLeadContinuationLinesAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 8, startColumn: 25, endLine: 8, endColumn: 26))
            .WithIterationNumber(1)
            .Build()
            .RunAsync();
    }
}
