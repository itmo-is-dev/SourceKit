using SourceKit.Analyzers.MemberAccessibility;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.MemberAccessibility;

public class FieldCannotBePublicAnalyzerTests : GeneratorTestBase<FieldCannotBePublicAnalyzer>
{
    [Fact]
    public async Task ShouldReportDiagnostic_WhenFieldIsPublic()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            namespace SourceKit.Analyzers.MemberAccessibility.Samples;

            public class PublicFieldTestCase
            {
                public object? _publicField;
            }

            """));

        WithExpectedDiagnostic(Diagnostic(FieldCannotBePublicAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 5, 20)
            .WithArguments("object?", "_publicField"));

        await RunAsync();
    }
}
