using Microsoft.CodeAnalysis.Testing;
using SourceKit.Analyzers.CodeStyle;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.CodeStyle;

public sealed class AddControlStatementBracesCodeFixTests
    : CodeFixTestBase<ControlStatementBodiesShouldUseBracesAnalyzer, AddControlStatementBracesCodeFixProvider>
{
    [Fact]
    public async Task ShouldAddBracesToMultilineIfAndLoops()
    {
        var sourceFile = SourceFile.CSharp("""
            public class Program
            {
                public void Run(bool first, bool second)
                {
                    if (first
                        && second)
                        Tick();

                    for (int index = 0; index < 3; index++)
                        Tick();

                    while (first)
                        Tick();
                }

                private static void Tick() { }
            }
            """);

        var fixedSourceFile = SourceFile.CSharp("""
            public class Program
            {
                public void Run(bool first, bool second)
                {
                    if (first
                        && second)
                    {
                        Tick();
                    }

                    for (int index = 0; index < 3; index++)
                    {
                        Tick();
                    }

                    while (first)
                    {
                        Tick();
                    }
                }

                private static void Tick() { }
            }
            """);

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedSourceFile)
            .WithExpectedDiagnostic(Diagnostic(ControlStatementBodiesShouldUseBracesAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 5, startColumn: 9, endLine: 5, endColumn: 11))
            .WithExpectedDiagnostic(Diagnostic(ControlStatementBodiesShouldUseBracesAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 9, startColumn: 9, endLine: 9, endColumn: 12))
            .WithExpectedDiagnostic(Diagnostic(ControlStatementBodiesShouldUseBracesAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 12, startColumn: 9, endLine: 12, endColumn: 14))
            .WithIterationNumber(1)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldAddBracesToForEachVariantsAndDoLoop()
    {
        var sourceFile = SourceFile.CSharp("""
            using System.Collections.Generic;
            using System.Threading.Tasks;

            public class Program
            {
                public async Task RunAsync(IAsyncEnumerable<int> items, (int, int)[] pairs, bool ready)
                {
                    await foreach (int item in items)
                        Tick(item);

                    foreach (var (left, right) in pairs)
                        Tick(left + right);

                    do
                        Tick(0); // The body always runs once.
                    while (ready);
                }

                private static void Tick(int value) { }
            }
            """);

        var fixedSourceFile = SourceFile.CSharp("""
            using System.Collections.Generic;
            using System.Threading.Tasks;

            public class Program
            {
                public async Task RunAsync(IAsyncEnumerable<int> items, (int, int)[] pairs, bool ready)
                {
                    await foreach (int item in items)
                    {
                        Tick(item);
                    }

                    foreach (var (left, right) in pairs)
                    {
                        Tick(left + right);
                    }

                    do
                    {
                        Tick(0); // The body always runs once.
                    }
                    while (ready);
                }

                private static void Tick(int value) { }
            }
            """);

        CodeFixTest<DefaultVerifier> test = CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedSourceFile)
            .WithExpectedDiagnostic(Diagnostic(ControlStatementBodiesShouldUseBracesAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 8, startColumn: 15, endLine: 8, endColumn: 22))
            .WithExpectedDiagnostic(Diagnostic(ControlStatementBodiesShouldUseBracesAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 11, startColumn: 9, endLine: 11, endColumn: 16))
            .WithExpectedDiagnostic(Diagnostic(ControlStatementBodiesShouldUseBracesAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 14, startColumn: 9, endLine: 14, endColumn: 11))
            .WithIterationNumber(1)
            .Build();

        test.ReferenceAssemblies = ReferenceAssemblies.Net.Net90;

        await test.RunAsync();
    }

    [Fact]
    public async Task ShouldAddBracesToNestedStatementsAndPreserveElseAndComment()
    {
        var sourceFile = SourceFile.CSharp("""
            public class Program
            {
                public void Run(bool ready, bool first, bool second, bool third)
                {
                    while (ready)
                        if (first
                            && second)
                            // Both flags are required.
                            Tick();
                        else if (second
                            && third)
                            Tick();
                }

                private static void Tick() { }
            }
            """);

        var fixedSourceFile = SourceFile.CSharp("""
            public class Program
            {
                public void Run(bool ready, bool first, bool second, bool third)
                {
                    while (ready)
                    {
                        if (first
                            && second)
                        {
                            // Both flags are required.
                            Tick();
                        }
                        else if (second
                            && third)
                        {
                            Tick();
                        }
                    }
                }

                private static void Tick() { }
            }
            """);

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedSourceFile)
            .WithExpectedDiagnostic(Diagnostic(ControlStatementBodiesShouldUseBracesAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 5, startColumn: 9, endLine: 5, endColumn: 14))
            .WithExpectedDiagnostic(Diagnostic(ControlStatementBodiesShouldUseBracesAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 6, startColumn: 13, endLine: 6, endColumn: 15))
            .WithExpectedDiagnostic(Diagnostic(ControlStatementBodiesShouldUseBracesAnalyzer.Descriptor)
                .WithSpan(sourceFile.FilePath, startLine: 10, startColumn: 18, endLine: 10, endColumn: 20))
            .WithIterationNumber(1)
            .Build()
            .RunAsync();
    }
}
