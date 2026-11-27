using Microsoft.CodeAnalysis.Testing;
using SourceKit.Analyzers.Annotations.MustBePartial;
using SourceKit.Analyzers.MustBePartial;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.MustBePartial;

public class TypesMustBePartialAnalyzerTests : GeneratorTestBase<TypeMustBePartialAnalyzer>
{
    [Fact]
    public async Task ShouldReportDiagnostic_WhenTypeIsNotPartial()
    {
        var sourceFile = SourceFile.CSharp("""
            namespace SourceKit.Analyzers.MustBePartial.Samples;

            public class NonPartialDerivative : IPartialBase { }
            """);

        var interfaceSource = SourceFile.CSharp("""
            using SourceKit.Analyzers.Annotations.MustBePartial;

            namespace SourceKit.Analyzers.MustBePartial.Samples;

            [DerivativesMustBePartial]
            public interface IPartialBase { }

            """);

        DiagnosticResult diagnostic = Diagnostic(TypeMustBePartialAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 3, 14)
            .WithArguments("NonPartialDerivative");

        await GeneratorTest
            .WithSource(sourceFile)
            .WithSource(interfaceSource)
            .WithAdditionalReference(typeof(DerivativesMustBePartialAttribute).Assembly)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldReportNoDiagnostic_WhenTypeIsPartial()
    {
        await GeneratorTest
            .WithSource(SourceFile.CSharp("""
                namespace SourceKit.Analyzers.MustBePartial.Samples;

                public partial class PartialDerivative : IPartialBase
                {

                }
                """))
            .WithSource(SourceFile.CSharp("""
                using SourceKit.Analyzers.Annotations.MustBePartial;

                namespace SourceKit.Analyzers.MustBePartial.Samples;

                [DerivativesMustBePartial]
                public interface IPartialBase { }

                """))
            .WithAdditionalReference(typeof(DerivativesMustBePartialAttribute).Assembly)
            .Build()
            .RunAsync();
    }
}