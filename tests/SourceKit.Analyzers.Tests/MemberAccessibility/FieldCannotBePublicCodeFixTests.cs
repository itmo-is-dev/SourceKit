using Microsoft.CodeAnalysis.Testing;
using SourceKit.Analyzers.MemberAccessibility;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.MemberAccessibility;

public class FieldCannotBePublicCodeFixTests : CodeFixTestBase<FieldCannotBePublicAnalyzer, FieldCannotBePublicCodeFixProvider>
{
    [Fact]
    public async Task ShouldMakePropertyPublic_WhenDiagnosticReported()
    {
        var sourceFile = SourceFile.CSharp("""
            namespace SourceKit.Analyzers.MemberAccessibility.Samples;

            public class PublicFieldTestCase
            {
                public object? _publicField;
            }

            """);

        var fixedSourceFile = SourceFile.CSharp("""
            namespace SourceKit.Analyzers.MemberAccessibility.Samples;

            public class PublicFieldTestCase
            {
                private object? _publicField;
            }

            """);

        DiagnosticResult diagnostic = Diagnostic(FieldCannotBePublicAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 5, 20)
            .WithArguments("object?", "_publicField");

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedSourceFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }
}
