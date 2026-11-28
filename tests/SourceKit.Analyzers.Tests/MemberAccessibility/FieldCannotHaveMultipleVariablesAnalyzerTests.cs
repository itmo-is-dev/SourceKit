using SourceKit.Analyzers.MemberAccessibility;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.MemberAccessibility;

public class FieldCannotHaveMultipleVariablesAnalyzerTests : GeneratorTestBase<FieldCannotHaveMultipleVariablesAnalyzer>
{
    [Fact]
    public async Task ShouldReportDiagnostic_WhenMultipleFields()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            namespace SourceKit.Analyzers.MemberAccessibility.Samples;

            public class MultipleFieldsCase
            {
                private object? _first, _second, _third;
            }

            """));

        WithExpectedDiagnostic(Diagnostic(FieldCannotHaveMultipleVariablesAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 5, 5));

        WithDisabledDiagnostics("CS0169");

        await RunAsync();
    }
}
