using Microsoft.CodeAnalysis.Testing;
using SourceKit.Analyzers.MemberAccessibility;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.MemberAccessibility;

public class FieldCannotHaveMultipleVariablesCodeFixTests :
    CodeFixTestBase<FieldCannotHaveMultipleVariablesAnalyzer, FieldCannotHaveMultipleVariablesCodeFixProvider>
{
    [Fact]
    public async Task ShouldMakePropertyPublic_WhenDiagnosticReported()
    {
        var sourceFile = SourceFile.CSharp("""
            namespace SourceKit.Analyzers.MemberAccessibility.Samples;

            public class MultipleFieldsCase
            {
                private object? _first, _second, _third;
            }

            """);

        var fixedSourceFile = SourceFile.CSharp("""
            namespace SourceKit.Analyzers.MemberAccessibility.Samples;

            public class MultipleFieldsCase
            {
                private object? _first;
                private object? _second;
                private object? _third;
            }

            """);

        DiagnosticResult diagnostic = Diagnostic(FieldCannotHaveMultipleVariablesAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 5, 5);

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedSourceFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }
}
