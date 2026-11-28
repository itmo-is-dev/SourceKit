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
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            namespace SourceKit.Analyzers.MustBePartial.Samples;

            public class NonPartialDerivative : IPartialBase { }
            """));

        WithSource(SourceFile.CSharp("""
            using SourceKit.Analyzers.Annotations.MustBePartial;

            namespace SourceKit.Analyzers.MustBePartial.Samples;

            [DerivativesMustBePartial]
            public interface IPartialBase { }

            """));

        WithAdditionalReference(typeof(DerivativesMustBePartialAttribute).Assembly);

        WithExpectedDiagnostic(Diagnostic(TypeMustBePartialAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 3, 14)
            .WithArguments("NonPartialDerivative"));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportNoDiagnostic_WhenTypeIsPartial()
    {
        WithSource(SourceFile.CSharp("""
            namespace SourceKit.Analyzers.MustBePartial.Samples;

            public partial class PartialDerivative : IPartialBase
            {

            }
            """));

        WithSource(SourceFile.CSharp("""
            using SourceKit.Analyzers.Annotations.MustBePartial;

            namespace SourceKit.Analyzers.MustBePartial.Samples;

            [DerivativesMustBePartial]
            public interface IPartialBase { }

            """));

        WithAdditionalReference(typeof(DerivativesMustBePartialAttribute).Assembly);

        await RunAsync();
    }
}