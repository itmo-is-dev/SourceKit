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
    [InlineData("{|#0:var|} task = Task.FromResult(new Annotated());", true)]
    [InlineData("{|#0:var|} task = ValueTask.FromResult<AnnotatedValue?>(null);", true)]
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
    [InlineData("{|#0:var|} task = Task.FromResult(new Derived());", false)]
    [InlineData("{|#0:var|} task = ValueTask.FromResult(new Other.Annotated());", false)]
    [InlineData("{|#0:var|} task = new Other.Task<Annotated>();", false)]
    public async Task ReportSuppressions_ShouldMatchTypeAnnotation_WhenVarDiagnosticIsReported(
        string statement,
        bool isSuppressed)
    {
        // Arrange
        const string diagnosticId = "IDE0008";

        WithSource(SourceFile.CSharp($$"""
            #nullable enable
            using System.Threading.Tasks;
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
                class Task<T>;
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

    [Theory]
    [InlineData("{|#0:var|} result = Read();", true)]
    [InlineData("{|#0:var|} result = (Read())!;", true)]
    [InlineData("{|#0:var|} result = input?.FormatValue();", true)]
    [InlineData("{|#0:var|} result = 42.FormatValue();", true)]
    [InlineData("{|#0:var|} task = ReadAsync();", true)]
    [InlineData("{|#0:var|} result = await ReadAsync();", true)]
    [InlineData("{|#0:var|} result = await ReadAsync().ConfigureAwait(false);", true)]
    [InlineData("{|#0:var|} task = ReadValueAsync();", true)]
    [InlineData("{|#0:var|} result = await ReadValueAsync();", true)]
    [InlineData("{|#0:var|} result = await ReadValueAsync().ConfigureAwait(false);", true)]
    [InlineData("ref {|#0:var|} item = ref ReadRef();", true)]
    [InlineData("{|#0:var|} result = ReadPlain();", false)]
    [InlineData("{|#0:var|} result = await Task.FromResult(Read());", false)]
    [InlineData("{|#0:var|} result = ReadPlain(Read());", false)]
    [InlineData("{|#0:var|} result = Read().Trim();", false)]
    [InlineData("{|#0:var|} result = input?.FormatValue().Length;", false)]
    [InlineData("{|#0:var|} result = (object)Read();", false)]
    [InlineData("{|#0:var|} result = ReadOther();", false)]
    [InlineData("Read(out {|#0:var|} item);", false)]
    [InlineData("foreach ({|#0:var|} item in ReadItems()) { _ = item; }", false)]
    public async Task ReportSuppressions_ShouldMatchReturnAnnotation_WhenVarDiagnosticIsReported(
        string statement,
        bool isSuppressed)
    {
        // Arrange
        const string diagnosticId = "IDE0008";

        WithSource(SourceFile.CSharp($$"""
            #nullable enable
            using System.Threading.Tasks;
            using SourceKit.Analyzers.Annotations.CodeStyle;

            static class Example
            {
                public static async Task Run(string? input)
                {
                    await Task.Yield();
                    {{statement}}
                }

                [return: AllowsVarKeyword]
                private static string Read() => "";

                [return: AllowsVarKeyword]
                private static string Read(out string item) => item = "";

                [return: AllowsVarKeyword]
                private static string[] ReadItems() => [];

                [return: AllowsVarKeyword]
                private static Task<string> ReadAsync() => Task.FromResult("");

                [return: AllowsVarKeyword]
                private static ValueTask<string> ReadValueAsync() => ValueTask.FromResult("");

                [return: AllowsVarKeyword]
                private static ref string ReadRef() => throw new System.NotImplementedException();

                [return: AllowsVarKeyword]
                private static string FormatValue<T>(this T value) => "";

                private static string ReadPlain(string value = "") => value;

                [return: Other.AllowsVarKeyword]
                private static string ReadOther() => "";
            }

            namespace Other
            {
                class AllowsVarKeywordAttribute : System.Attribute;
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
