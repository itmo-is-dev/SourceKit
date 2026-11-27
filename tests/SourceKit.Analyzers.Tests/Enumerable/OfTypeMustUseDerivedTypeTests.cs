using Microsoft.CodeAnalysis.Testing;
using SourceKit.Analyzers.Enumerable;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.Enumerable;

public class OfTypeMustUseDerivedTypeTests : GeneratorTestBase<OfTypeMustUseDerivedTypeAnalyzer>
{
    [Fact]
    public async Task ShouldReportDiagnostic_WhenUsedWithNotDerivedType()
    {
        var sourceFile = SourceFile.CSharp("""
            using System.Collections.Generic;
            using System.Linq;

            namespace SourceKit.Analyzers.Enumerable.Samples.OfTypeMustUseDerivedType;

            public class OfTypeSample
            {
                public IEnumerable<int> A(IEnumerable<string> a)
                {
                    return a.OfType<int>();
                }
            }
            """);

        DiagnosticResult diagnostic = Diagnostic(OfTypeMustUseDerivedTypeAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 10, 16)
            .WithArguments(nameof(Int32), nameof(String));

        await GeneratorTest
            .WithSource(sourceFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }
}