using SourceKit.Analyzers.CodeStyle;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.CodeStyle;

public sealed class BinaryOperatorsShouldLeadContinuationLinesAnalyzerTests
    : GeneratorTestBase<BinaryOperatorsShouldLeadContinuationLinesAnalyzer>
{
    [Fact]
    public async Task ShouldReportDiagnostics_WhenOperatorsEndConditionLines()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            public class Program
            {
                public bool Check(bool first, bool second)
                {
                    if (first &&
                        second)
                    {
                        return true;
                    }

                    if (first ||
                        second)
                    {
                        return true;
                    }

                    if (first &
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
            """));

        WithExpectedDiagnostic(Diagnostic(BinaryOperatorsShouldLeadContinuationLinesAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 5, startColumn: 19, endLine: 5, endColumn: 21));

        WithExpectedDiagnostic(Diagnostic(BinaryOperatorsShouldLeadContinuationLinesAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 11, startColumn: 19, endLine: 11, endColumn: 21));

        WithExpectedDiagnostic(Diagnostic(BinaryOperatorsShouldLeadContinuationLinesAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 17, startColumn: 19, endLine: 17, endColumn: 20));

        WithExpectedDiagnostic(Diagnostic(BinaryOperatorsShouldLeadContinuationLinesAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 23, startColumn: 19, endLine: 23, endColumn: 20));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldNotReportDiagnostic_WhenOperatorLeadsContinuationOrStaysWithBothOperands()
    {
        WithSource(SourceFile.CSharp("""
            public class Program
            {
                public bool Check(bool first, bool second, bool third)
                {
                    if (first && second
                        || third)
                    {
                        return true;
                    }

                    return false;
                }
            }
            """));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldNotReportDiagnostic_ForOtherOperatorsInIfConditions()
    {
        WithSource(SourceFile.CSharp("""
            public class Program
            {
                public bool Check(bool first, bool second, int left, int right)
                {
                    if (left >
                        right)
                    {
                        return true;
                    }

                    if (first ^
                        second)
                    {
                        return true;
                    }

                    return false;
                }
            }
            """));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldNotReportDiagnostic_ForLoopConditionOrLambdaBody()
    {
        WithSource(SourceFile.CSharp("""
            using System;

            public class Program
            {
                public bool Check(bool first, bool second, bool[] values)
                {
                    while (first ||
                        second)
                    {
                        break;
                    }

                    if (Array.Exists(values, value => value &&
                        first))
                    {
                        return true;
                    }

                    return false;
                }
            }
            """));

        await RunAsync();
    }
}
