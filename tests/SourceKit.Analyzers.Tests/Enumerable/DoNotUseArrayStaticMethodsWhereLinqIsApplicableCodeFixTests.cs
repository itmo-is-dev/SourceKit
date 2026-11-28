using Microsoft.CodeAnalysis.Testing;
using SourceKit.Analyzers.Enumerable;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.Enumerable;

public sealed class DoNotUseArrayStaticMethodsWhereLinqIsApplicableCodeFixTests
    : CodeFixTestBase<DoNotUseArrayStaticMethodsWhereLinqIsApplicable, DoNotUseArrayStaticMethodsWhereLinqIsApplicableCodeFixProvider>
{
    [Fact]
    public async Task ShouldReplaceLambdaConversionAndAddLinqImport()
    {
        var sourceFile = SourceFile.CSharp("""
            using System;

            public class Program
            {
                public string[] Convert(int[] values) => Array.ConvertAll(values, value => value.ToString());
            }
            """);

        var fixedSourceFile = SourceFile.CSharp("""
            using System;
            using System.Linq;

            public class Program
            {
                public string[] Convert(int[] values) => values.Select(value => value.ToString()).ToArray();
            }
            """);

        DiagnosticResult diagnostic = Diagnostic(DoNotUseArrayStaticMethodsWhereLinqIsApplicable.Descriptor)
            .WithArguments("ConvertAll")
            .WithSpan(sourceFile.FilePath, startLine: 5, startColumn: 46, endLine: 5, endColumn: 97);

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedSourceFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldReplaceMethodGroupConversionWithExistingLinqImport()
    {
        var sourceFile = SourceFile.CSharp("""
            using System.Linq;
            using static System.Array;

            public class Program
            {
                public string[] Convert(int[] values) => ConvertAll(values, Format);

                private static string Format(int value) => value.ToString();
            }
            """);

        var fixedSourceFile = SourceFile.CSharp("""
            using System.Linq;
            using static System.Array;

            public class Program
            {
                public string[] Convert(int[] values) => values.Select(Format).ToArray();

                private static string Format(int value) => value.ToString();
            }
            """);

        DiagnosticResult diagnostic = Diagnostic(DoNotUseArrayStaticMethodsWhereLinqIsApplicable.Descriptor)
            .WithArguments("ConvertAll")
            .WithSpan(sourceFile.FilePath, startLine: 6, startColumn: 46, endLine: 6, endColumn: 72);

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedSourceFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldReplaceTypedConverterWithInvokeMethodGroup()
    {
        var sourceFile = SourceFile.CSharp("""
            using System;
            using System.Linq;

            public class Program
            {
                public string[] Convert(int[] values)
                {
                    Converter<int, string> converter = static value => value.ToString();

                    return Array.ConvertAll<int, string>(values, converter);
                }
            }
            """);

        var fixedSourceFile = SourceFile.CSharp("""
            using System;
            using System.Linq;

            public class Program
            {
                public string[] Convert(int[] values)
                {
                    Converter<int, string> converter = static value => value.ToString();

                    return values.Select<int, string>(converter.Invoke).ToArray();
                }
            }
            """);

        DiagnosticResult diagnostic = Diagnostic(DoNotUseArrayStaticMethodsWhereLinqIsApplicable.Descriptor)
            .WithArguments("ConvertAll")
            .WithSpan(sourceFile.FilePath, startLine: 10, startColumn: 16, endLine: 10, endColumn: 64);

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedSourceFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldQualifyLinqCalls_WhenExtensionMethodWouldShadowSelect()
    {
        var sourceFile = SourceFile.CSharp("""
            using System;
            using System.Linq;

            namespace Sample;

            public class Program
            {
                public int[] Convert(int[] values) => Array.ConvertAll(values, value => value + 1);
            }

            public static class CustomExtensions
            {
                public static int[] Select(this int[] values, Func<int, int> selector) => values;
            }
            """);

        var fixedSourceFile = SourceFile.CSharp("""
            using System;
            using System.Linq;

            namespace Sample;

            public class Program
            {
                public int[] Convert(int[] values) => global::System.Linq.Enumerable.ToArray(global::System.Linq.Enumerable.Select<int, int>(values, value => value + 1));
            }

            public static class CustomExtensions
            {
                public static int[] Select(this int[] values, Func<int, int> selector) => values;
            }
            """);

        DiagnosticResult diagnostic = Diagnostic(DoNotUseArrayStaticMethodsWhereLinqIsApplicable.Descriptor)
            .WithArguments("ConvertAll")
            .WithSpan(sourceFile.FilePath, startLine: 8, startColumn: 43, endLine: 8, endColumn: 87);

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedSourceFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldReplaceArrayPredicateMethodsWithLinqEquivalents()
    {
        var sourceFile = SourceFile.CSharp("""
            using System;
            using System.Linq;

            public class Program
            {
                public bool HasMatch(int[] values) => Array.Exists(values, value => value > 0);
                public bool AllMatch(int[] values) => Array.TrueForAll(values, value => value > 0);
                public int FindFirstMatch(int[] values) => Array.Find(values, value => value > 0);
                public int FindLastMatch(int[] values) => Array.FindLast(values, value => value > 0);
                public int[] FindMatches(int[] values, Predicate<int> predicate) => Array.FindAll(values, predicate);
            }
            """);

        var fixedSourceFile = SourceFile.CSharp("""
            using System;
            using System.Linq;

            public class Program
            {
                public bool HasMatch(int[] values) => values.Any(value => value > 0);
                public bool AllMatch(int[] values) => values.All(value => value > 0);
                public int FindFirstMatch(int[] values) => values.FirstOrDefault(value => value > 0);
                public int FindLastMatch(int[] values) => values.LastOrDefault(value => value > 0);
                public int[] FindMatches(int[] values, Predicate<int> predicate) => values.Where(predicate.Invoke).ToArray();
            }
            """);

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedSourceFile)
            .WithExpectedDiagnostic(Diagnostic(DoNotUseArrayStaticMethodsWhereLinqIsApplicable.Descriptor)
                .WithArguments("Exists")
                .WithSpan(sourceFile.FilePath, startLine: 6, startColumn: 43, endLine: 6, endColumn: 83))
            .WithExpectedDiagnostic(Diagnostic(DoNotUseArrayStaticMethodsWhereLinqIsApplicable.Descriptor)
                .WithArguments("TrueForAll")
                .WithSpan(sourceFile.FilePath, startLine: 7, startColumn: 43, endLine: 7, endColumn: 87))
            .WithExpectedDiagnostic(Diagnostic(DoNotUseArrayStaticMethodsWhereLinqIsApplicable.Descriptor)
                .WithArguments("Find")
                .WithSpan(sourceFile.FilePath, startLine: 8, startColumn: 48, endLine: 8, endColumn: 86))
            .WithExpectedDiagnostic(Diagnostic(DoNotUseArrayStaticMethodsWhereLinqIsApplicable.Descriptor)
                .WithArguments("FindLast")
                .WithSpan(sourceFile.FilePath, startLine: 9, startColumn: 47, endLine: 9, endColumn: 89))
            .WithExpectedDiagnostic(Diagnostic(DoNotUseArrayStaticMethodsWhereLinqIsApplicable.Descriptor)
                .WithArguments("FindAll")
                .WithSpan(sourceFile.FilePath, startLine: 10, startColumn: 73, endLine: 10, endColumn: 105))
            .WithIterationNumber(1)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldNotOfferCodeFix_WhenFindPredicateMutatesArray()
    {
        var sourceFile = SourceFile.CSharp("""
            using System;

            public class Program
            {
                public int FindMatch(int[] values) => Array.Find(values, _ => (values[0] = 2) > 0);
            }
            """);

        DiagnosticResult diagnostic = Diagnostic(DoNotUseArrayStaticMethodsWhereLinqIsApplicable.Descriptor)
            .WithArguments("Find")
            .WithSpan(sourceFile.FilePath, startLine: 5, startColumn: 43, endLine: 5, endColumn: 87);

        CodeFixTest<DefaultVerifier> test = CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(sourceFile)
            .WithExpectedDiagnostic(diagnostic)
            .WithIterationNumber(0)
            .Build();

        test.NumberOfIncrementalIterations = 0;
        test.FixedState.ExpectedDiagnostics.Add(diagnostic);

        await test.RunAsync();
    }
}
