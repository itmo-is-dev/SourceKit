using SourceKit.Analyzers.Annotations.CodeStyle;
using SourceKit.Analyzers.CodeStyle;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.CodeStyle;

public sealed class AllowsVarKeywordSuppressorTests : AnalyzerTestBase<AllowsVarKeywordSuppressor>
{
    [Theory]
    [InlineData("{|#0:var|} result = new Annotated();", true)]
    [InlineData("{|#0:var|} result = new AnnotatedGeneric<int>();", true)]
    [InlineData("{|#0:var|} result = new Outer<int>.AnnotatedNested<string>();", true)]
    [InlineData("{|#0:var|} result = (IAnnotated?)null;", true)]
    [InlineData("{|#0:var|} result = (AnnotatedValue?)null;", true)]
    [InlineData("{|#0:var|} result = annotatedParameter;", true)]
    [InlineData("foreach ({|#0:var|} item in items) { _ = item; }", true)]
    [InlineData("GetItem(out {|#0:var|} item);", true)]
    [InlineData("ref {|#0:var|} item = ref GetItemRef();", true)]
    [InlineData("{|#0:var|} result = (object)new Annotated();", false)]
    [InlineData("{|#0:var|} result = new PlainGeneric<Annotated>();", false)]
    [InlineData("{|#0:var|} result = new Annotated[1];", false)]
    [InlineData("{|#0:var|} result = new Derived();", false)]
    [InlineData("{|#0:var|} result = new AnnotatedGeneric<int>.PlainNested();", false)]
    [InlineData("{|#0:var|} result = constrainedParameter;", false)]
    [InlineData("{|#0:var|} result = new Other.Annotated();", false)]
    public async Task ReportSuppressions_ShouldMatchTypeAnnotation_WhenVarDiagnosticIsReported(
        string statement,
        bool isSuppressed)
    {
        // Arrange
        const string diagnosticId = "IDE0008";

        WithSource(SourceFile.CSharp($$"""
            #nullable enable
            using SourceKit.Analyzers.Annotations.CodeStyle;

            static class Example
            {
                public static void Run<[AllowsVarKeyword] TAnnotated, TConstrained>(
                    TAnnotated annotatedParameter,
                    TConstrained constrainedParameter,
                    Annotated[] items)
                    where TConstrained : Annotated
                {
                    {{statement}}
                }

                private static void GetItem(out Annotated item) => item = new Annotated();
                private static ref Annotated GetItemRef() => throw new System.NotImplementedException();
            }

            [AllowsVarKeyword]
            class Annotated;

            [AllowsVarKeyword]
            interface IAnnotated;

            [AllowsVarKeyword]
            struct AnnotatedValue;

            [AllowsVarKeyword]
            class AnnotatedGeneric<T>
            {
                public class PlainNested;
            }

            class PlainGeneric<T>;
            class Derived : Annotated;

            class Outer<T>
            {
                [AllowsVarKeyword]
                public class AnnotatedNested<TValue>;
            }

            namespace Other
            {
                class AllowsVarKeywordAttribute : System.Attribute;

                [AllowsVarKeyword]
                class Annotated;
            }
            """));

        WithAdditionalReference(typeof(AllowsVarKeywordAttribute).Assembly);
        AddAnalyzer(AnalyzerRepository.Analyzer(diagnosticId));
        WithDisabledDiagnostics("IDE0160");

        WithExpectedDiagnostic(Diagnostic(AnalyzerRepository.Descriptor(diagnosticId))
            .WithLocation(0)
            .WithIsSuppressed(isSuppressed));

        // Act and assert
        await RunAsync();
    }
}
