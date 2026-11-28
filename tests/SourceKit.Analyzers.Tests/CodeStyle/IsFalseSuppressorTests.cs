using Microsoft.CodeAnalysis.Diagnostics;
using SourceKit.Analyzers.CodeStyle;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.CodeStyle;

public sealed class IsFalseSuppressorTests : AnalyzerTestBase<IsFalseSuppressor>
{
    [Fact]
    public async Task IfValueIsFalse_ShouldReportDiagnostics_WhenNoSuppressorAllied()
    {
        var sourceFile = SourceFile.CSharp("""
            using System;

            namespace SourceKit.Analyzers.Collections.Samples.Dictionary;

            public class Program
            {
                public void Main(bool value)
                {
                    if (value is false)
                    {
                        Console.WriteLine("abc");
                    }
                }
            }
            """);

        WithSource(sourceFile);
        WithDisabledDiagnostics("IDE0160");

        WithExpectedDiagnostic(Diagnostic(AnalyzerRepository.Descriptor("IDE0100"))
            .WithSpan(sourceFile.FilePath, startLine: 9, startColumn: 19, endLine: 9, endColumn: 21)
            .WithSpan(sourceFile.FilePath, startLine: 9, startColumn: 19, endLine: 9, endColumn: 21));
        
        await RunAsync();
    }

    // Add all IDE analyzers
    protected override IEnumerable<DiagnosticAnalyzer> GetDiagnosticAnalyzers()
    {
        yield return new IsFalseSuppressor();
        yield return AnalyzerRepository.Analyzer("IDE0100");
    }
}
