using Microsoft.CodeAnalysis.Testing;
using SourceKit.Analyzers.Enumerable;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.Enumerable;

public sealed class KeepSpreadOperatorSimpleAnalyzerTests : GeneratorTestBase<KeepSpreadOperatorSimpleAnalyzer>
{
    [Fact]
    public async Task ShouldNotReportDiagnostic_WhenSpreadOperandsAreIdentifiers()
    {
        var sourceFile = SourceFile.CSharp("""
            public class Model
            {
                private readonly int[] _fallback = [1];

                public int[] Copy(int[] values)
                {
                    int[] local = [2];

                    return [values.Length, .. values, .. local, .. _fallback];
                }
            }
            """);

        await GeneratorTest
            .WithSource(sourceFile)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenSpreadOperandIsMethodCall()
    {
        var sourceFile = SourceFile.CSharp("""
            public class Model
            {
                public int[] Copy() => [.. GetValues()];

                private int[] GetValues() => [1];
            }
            """);

        DiagnosticResult diagnostic = Diagnostic(KeepSpreadOperatorSimpleAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 3, startColumn: 29, endLine: 3, endColumn: 43);

        await GeneratorTest
            .WithSource(sourceFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenSpreadOperandIsQualifiedField()
    {
        var sourceFile = SourceFile.CSharp("""
            public class Model
            {
                private readonly int[] _values = [1];

                public int[] Copy() => [.. this._values];
            }
            """);

        DiagnosticResult diagnostic = Diagnostic(KeepSpreadOperatorSimpleAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 5, startColumn: 29, endLine: 5, endColumn: 44);

        await GeneratorTest
            .WithSource(sourceFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnosticForEachSpreadWithNonIdentifierOperand()
    {
        var sourceFile = SourceFile.CSharp("""
            public class Model
            {
                public int[] Copy(int[][] values) => [.. values[0], .. (values[1])];
            }
            """);

        DiagnosticResult elementAccess = Diagnostic(KeepSpreadOperatorSimpleAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 3, startColumn: 43, endLine: 3, endColumn: 55);

        DiagnosticResult parenthesized = Diagnostic(KeepSpreadOperatorSimpleAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 3, startColumn: 57, endLine: 3, endColumn: 71);

        await GeneratorTest
            .WithSource(sourceFile)
            .WithExpectedDiagnostic(elementAccess)
            .WithExpectedDiagnostic(parenthesized)
            .Build()
            .RunAsync();
    }
}
