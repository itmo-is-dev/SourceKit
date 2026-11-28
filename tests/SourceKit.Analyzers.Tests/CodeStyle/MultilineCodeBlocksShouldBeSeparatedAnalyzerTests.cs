using Microsoft.CodeAnalysis.Testing;
using SourceKit.Analyzers.CodeStyle;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.CodeStyle;

public sealed class MultilineCodeBlocksShouldBeSeparatedAnalyzerTests
    : GeneratorTestBase<MultilineCodeBlocksShouldBeSeparatedAnalyzer>
{
    [Fact]
    public async Task ShouldReportDiagnostic_WhenMultilineBlockIsNotSeparatedByLineBreaks()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            using System;
            using System.Linq;

            namespace Test;

            public class Program
            {
                public void Main(int scalar)
                {
                    var top = scalar / 2;
                    for (int i = 0; i < top; i++)
                    {
                        Console.WriteLine(i);
                    }

                    if (scalar > 0)
                    {
                        Console.WriteLine(1);
                    }
                    // Reuse the loop bound for the query.
                    var single = top;

                    var values = Enumerable
                        .Range(0, single)
                        .Select(x => x * 2);
                    var sum = values.Sum();
                    Console.WriteLine(sum);

                    var flag = top < 10;
                    if (flag)
                        Console.WriteLine(2);
                }
            }
            """));

        WithExpectedDiagnostic(Diagnostic(MultilineCodeBlocksShouldBeSeparatedAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 11, startColumn: 9, endLine: 11, endColumn: 12));

        WithExpectedDiagnostic(Diagnostic(MultilineCodeBlocksShouldBeSeparatedAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 21, startColumn: 9, endLine: 21, endColumn: 12));

        WithExpectedDiagnostic(Diagnostic(MultilineCodeBlocksShouldBeSeparatedAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 26, startColumn: 9, endLine: 26, endColumn: 12));

        WithExpectedDiagnostic(Diagnostic(MultilineCodeBlocksShouldBeSeparatedAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 30, startColumn: 9, endLine: 30, endColumn: 11));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldNotReportDiagnostic_WhenMultilineBlockIsSeparatedByLineBreaks()
    {
        WithSource(SourceFile.CSharp("""
            using System;
            using System.Linq;

            namespace Test;

            public class Program
            {
                public void Main(int scalar)
                {
                    var top = scalar / 2;

                    for (int i = 0; i < top; i++)
                    {
                        Console.WriteLine(i);
                    }

                    if (scalar > 0)
                    {
                        Console.WriteLine(1);
                    }

                    // Reuse the loop bound for the query.
                    var single = top;

                    var values = Enumerable
                        .Range(0, single)
                        .Select(x => x * 2);

                    var sum = values.Sum();
                    Console.WriteLine(sum);

                    var flag = top < 10;

                    if (flag)
                        Console.WriteLine(2);
                }
            }
            """));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportOneDiagnostic_WhenAdjacentStatementsAreBothMultiline()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            using System;

            public class Program
            {
                public void Print(bool first, bool second)
                {
                    if (first)
                    {
                        Console.WriteLine(1);
                    }
                    if (second)
                    {
                        Console.WriteLine(2);
                    }
                }
            }
            """));

        WithExpectedDiagnostic(Diagnostic(MultilineCodeBlocksShouldBeSeparatedAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 11, startColumn: 9, endLine: 11, endColumn: 11));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenEmbeddedBlockCommentMakesStatementMultiline()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            using System;

            public class Program
            {
                public void PrintTotal()
                {
                    int total = 1 /* Include the initial value alongside
                                     the additional value. */ + 2;
                    Console.WriteLine(total);
                }
            }
            """));

        WithExpectedDiagnostic(Diagnostic(MultilineCodeBlocksShouldBeSeparatedAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 9, startColumn: 9, endLine: 9, endColumn: 16));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenSwitchCaseBreakFollowsUnbracedIf()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            using System;

            public class Program
            {
                public void PrintIfEnabled(int number, bool enabled)
                {
                    switch (number)
                    {
                        case 1:
                            if (enabled)
                                Console.WriteLine(number);
                            break;
                    }
                }
            }
            """));

        WithExpectedDiagnostic(Diagnostic(MultilineCodeBlocksShouldBeSeparatedAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 12, startColumn: 17, endLine: 12, endColumn: 22));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenConsumerImmediatelyFollowsRawStringDeclaration()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp(""""
            public class Program
            {
                public int GetMessageLength()
                {
                    string message = """
                        First line.
                        Second line.
                        """;
                    return message.Length;
                }
            }
            """"));

        WithExpectedDiagnostic(Diagnostic(MultilineCodeBlocksShouldBeSeparatedAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 9, startColumn: 9, endLine: 9, endColumn: 15));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenUnbracedGuardClausesAreAdjacent()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            public class Program
            {
                public bool CanProceed(bool hasAccess, bool isReady)
                {
                    if (hasAccess is false)
                        return false;
                    if (isReady is false)
                        return false;

                    return true;
                }
            }
            """));

        WithExpectedDiagnostic(Diagnostic(MultilineCodeBlocksShouldBeSeparatedAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 7, startColumn: 9, endLine: 7, endColumn: 11));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldSkipIncompleteDeclarationAndReportOtherStatementBoundary()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            using System;

            public class Program
            {
                public void Print(bool flag)
                {
                    Console.WriteLine(0);
                    var value =
                        ;
                    if (flag)
                        Console.WriteLine(1);
                    Console.WriteLine(2);
                }
            }
            """));

        WithExpectedDiagnostic(DiagnosticResult.CompilerError("CS1525")
            .WithArguments(";")
            .WithSpan(sourceFile.FilePath, startLine: 8, startColumn: 20, endLine: 8, endColumn: 20));

        WithExpectedDiagnostic(Diagnostic(MultilineCodeBlocksShouldBeSeparatedAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 12, startColumn: 9, endLine: 12, endColumn: 16));

        await RunAsync();
    }
}
