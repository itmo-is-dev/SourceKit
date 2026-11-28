using SourceKit.Analyzers.Enumerable;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.Enumerable;

public sealed class KeepSpreadOperatorSimpleAnalyzerTests : GeneratorTestBase<KeepSpreadOperatorSimpleAnalyzer>
{
    [Fact]
    public async Task ShouldNotReportDiagnostic_WhenSpreadOperandsAreIdentifiers()
    {
        WithSource(SourceFile.CSharp("""
            public class Model
            {
                private readonly int[] _fallback = [1];

                public int[] Copy(int[] values)
                {
                    int[] local = [2];

                    return [values.Length, .. values, .. local, .. _fallback];
                }
            }
            """));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenSpreadOperandIsMethodCall()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            public class Model
            {
                public int[] Copy() => [.. GetValues()];

                private int[] GetValues() => [1];
            }
            """));

        WithExpectedDiagnostic(Diagnostic(KeepSpreadOperatorSimpleAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 3, startColumn: 29, endLine: 3, endColumn: 43));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenSpreadOperandIsQualifiedField()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            public class Model
            {
                private readonly int[] _values = [1];

                public int[] Copy() => [.. this._values];
            }
            """));

        WithExpectedDiagnostic(Diagnostic(KeepSpreadOperatorSimpleAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 5, startColumn: 29, endLine: 5, endColumn: 44));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnosticForEachSpreadWithNonIdentifierOperand()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            public class Model
            {
                public int[] Copy(int[][] values) => [.. values[0], .. (values[1])];
            }
            """));

        WithExpectedDiagnostic(Diagnostic(KeepSpreadOperatorSimpleAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 3, startColumn: 43, endLine: 3, endColumn: 55));

        WithExpectedDiagnostic(Diagnostic(KeepSpreadOperatorSimpleAnalyzer.Descriptor)
            .WithSpan(sourceFile.FilePath, startLine: 3, startColumn: 57, endLine: 3, endColumn: 71));

        await RunAsync();
    }
}
