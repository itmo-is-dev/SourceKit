using SourceKit.Analyzers.MemberAccessibility;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.MemberAccessibility;

public class PropertyCannotBePrivateAnalyzerTests : GeneratorTestBase<PropertyCannotBePrivateAnalyzer>
{
    [Fact]
    public async Task ShouldReportDiagnostic_WhenPropertyIsPrivate()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            namespace SourceKit.Analyzers.MemberAccessibility.Samples;

            public class PrivatePropertyCase
            {
                private object? PrivateProperty { get; }
            }

            """));

        WithExpectedDiagnostic(Diagnostic(PropertyCannotBePrivateAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 5, 5)
            .WithArguments("object?", "PrivateProperty"));

        await RunAsync();
    }
}
