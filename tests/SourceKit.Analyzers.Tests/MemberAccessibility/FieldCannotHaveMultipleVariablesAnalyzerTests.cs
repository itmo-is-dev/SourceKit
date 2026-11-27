using Microsoft.CodeAnalysis.Testing;
using SourceKit.Analyzers.MemberAccessibility;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.MemberAccessibility;

public class FieldCannotHaveMultipleVariablesAnalyzerTests : GeneratorTestBase<FieldCannotHaveMultipleVariablesAnalyzer>
{
    [Fact]
    public async Task ShouldReportDiagnostic_WhenMultipleFields()
    {
        var sourceFile = SourceFile.CSharp("""
            namespace SourceKit.Analyzers.MemberAccessibility.Samples;

            public class MultipleFieldsCase
            {
                private object? _first, _second, _third;
            }

            """);

        DiagnosticResult diagnostic = Diagnostic(FieldCannotHaveMultipleVariablesAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 5, 5);

        await GeneratorTest
            .WithSource(sourceFile)
            .WithExpectedDiagnostic(diagnostic)
            .WithDisabledDiagnostics("CS0169")
            .Build()
            .RunAsync();
    }
}
