using SourceKit.Analyzers.CodeStyle;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;
using SourceKit.Tests.Common.Tools;

namespace SourceKit.Analyzers.Tests.CodeStyle;

public sealed class RedundantIsFalseSuppressorTests : AnalyzerTestBase<NoopDiagnosticAnalyzer>
{
    private const string DiagnosticId = "IDE0100";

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

        AddAnalyzer(AnalyzerRepository.Analyzer(DiagnosticId));

        WithExpectedDiagnostic(Diagnostic(AnalyzerRepository.Descriptor(DiagnosticId))
            .WithSpan(sourceFile.FilePath, startLine: 9, startColumn: 19, endLine: 9, endColumn: 21)
            .WithSpan(sourceFile.FilePath, startLine: 9, startColumn: 19, endLine: 9, endColumn: 21)
            .WithIsSuppressed(false));

        await RunAsync();
    }

    [Fact]
    public async Task IfValueIsFalse_ShouldSuppressDiagnostic_WhenSuppressorApplied()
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

        AddAnalyzer(AnalyzerRepository.Analyzer(DiagnosticId));
        AddAnalyzer(new RedundantIsFalseSuppressor());

        WithExpectedDiagnostic(Diagnostic(AnalyzerRepository.Descriptor(DiagnosticId))
            .WithSpan(sourceFile.FilePath, startLine: 9, startColumn: 19, endLine: 9, endColumn: 21)
            .WithSpan(sourceFile.FilePath, startLine: 9, startColumn: 19, endLine: 9, endColumn: 21)
            .WithIsSuppressed(true));

        await RunAsync();
    }
}
