using Microsoft.CodeAnalysis.Testing;
using SourceKit.Analyzers.CodeStyle;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.CodeStyle;

public sealed class ControlStatementBodiesShouldUseBracesAnalyzerTests
    : GeneratorTestBase<ControlStatementBodiesShouldUseBracesAnalyzer>
{
    [Fact]
    public async Task ShouldReportDiagnostic_WhenIfConditionSpansPhysicalLinesWithoutBraces()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            public class Program
            {
                public void Run(bool first, bool second)
                {
                    if (first
                        && second)
                        Tick();

                    if (
                        first)
                        Tick();
                    else if (second
                        && first)
                        Tick();
                }

                private static void Tick() { }
            }
            """));

        WithExpectedDiagnostic(Diagnostic(ControlStatementBodiesShouldUseBracesAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 5, startColumn: 9, endLine: 5, endColumn: 11));

        WithExpectedDiagnostic(Diagnostic(ControlStatementBodiesShouldUseBracesAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 9, startColumn: 9, endLine: 9, endColumn: 11));

        WithExpectedDiagnostic(Diagnostic(ControlStatementBodiesShouldUseBracesAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 12, startColumn: 14, endLine: 12, endColumn: 16));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenForOrWhileBodyOmitsBraces()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            public class Program
            {
                public void Run(bool ready)
                {
                    for (int index = 0; index < 3; index++)
                        Tick();

                    while (ready)
                        Tick();

                    for (; ready;);
                    while (ready);
                }

                private static void Tick() { }
            }
            """));

        WithDisabledDiagnostics("CS0642");

        WithExpectedDiagnostic(Diagnostic(ControlStatementBodiesShouldUseBracesAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 5, startColumn: 9, endLine: 5, endColumn: 12));

        WithExpectedDiagnostic(Diagnostic(ControlStatementBodiesShouldUseBracesAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 8, startColumn: 9, endLine: 8, endColumn: 14));

        WithExpectedDiagnostic(Diagnostic(ControlStatementBodiesShouldUseBracesAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 11, startColumn: 9, endLine: 11, endColumn: 12));

        WithExpectedDiagnostic(Diagnostic(ControlStatementBodiesShouldUseBracesAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 12, startColumn: 9, endLine: 12, endColumn: 14));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldNotReportDiagnostic_WhenBodyIsBracedOrStatementPermitsOmittingBraces()
    {
        WithSource(SourceFile.CSharp("""
            public class Program
            {
                public void Run(bool first, bool second, int[] values)
                {
                    if (first
                        && second)
                    {
                        Tick();
                    }

                    if (first)
                        Tick();
                    else
                        Tick();

                    if
                        (second)
                        Tick();

                    for (int index = 0; index < 3; index++)
                    {
                        Tick();
                    }

                    while (first)
                    {
                        Tick();
                    }

                    foreach (int value in values)
                        Tick();

                    do
                        Tick();
                    while (second);
                }

                private static void Tick() { }
            }
            """));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldNotReportDiagnostic_WhenStatementHeaderIsMalformed()
    {
        WithSource(SourceFile.CSharp("""
            public class Program
            {
                public void Run(bool ready)
                {
                    if (ready &&
                        )
                        Tick();

                    for (int index = ; index < 3; index++)
                        Tick();

                    while (ready && )
                        Tick();
                }

                private static void Tick() { }
            }
            """));

        CompilerDiagnostics = CompilerDiagnostics.None;

        await RunAsync();
    }
}
