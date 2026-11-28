using Microsoft.CodeAnalysis.Testing;
using SourceKit.Analyzers.Enumerable;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.Enumerable;

public sealed class DoNotUseArrayStaticMethodsWhereLinqIsApplicableTests : GeneratorTestBase<DoNotUseArrayStaticMethodsWhereLinqIsApplicable>
{
    [Fact]
    public async Task ShouldReportDiagnostic_WhenUsingArrayConvertAll()
    {
        var sourceFile = SourceFile.CSharp("""
            using System;

            public class Program
            {
                public string[] Convert(int[] values) => Array.ConvertAll(values, value => value.ToString());
            }
            """);

        DiagnosticResult diagnostic = Diagnostic(DoNotUseArrayStaticMethodsWhereLinqIsApplicable.Descriptor)
            .WithArguments("ConvertAll")
            .WithSpan(sourceFile.FilePath, startLine: 5, startColumn: 46, endLine: 5, endColumn: 97);

        await GeneratorTest
            .WithSource(sourceFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostics_WhenUsingAliasAndStaticImport()
    {
        var sourceFile = SourceFile.CSharp("""
            using ClrArray = System.Array;
            using static System.Array;

            public class Program
            {
                public string[] ConvertWithAlias(int[] values) => ClrArray.ConvertAll(values, value => value.ToString());
                public string[] ConvertWithStaticImport(int[] values) => ConvertAll(values, value => value.ToString());
            }
            """);

        DiagnosticResult aliasDiagnostic = Diagnostic(DoNotUseArrayStaticMethodsWhereLinqIsApplicable.Descriptor)
            .WithArguments("ConvertAll")
            .WithSpan(sourceFile.FilePath, startLine: 6, startColumn: 55, endLine: 6, endColumn: 109);

        DiagnosticResult staticDiagnostic = Diagnostic(DoNotUseArrayStaticMethodsWhereLinqIsApplicable.Descriptor)
            .WithArguments("ConvertAll")
            .WithSpan(sourceFile.FilePath, startLine: 7, startColumn: 62, endLine: 7, endColumn: 107);

        await GeneratorTest
            .WithSource(sourceFile)
            .WithExpectedDiagnostic(aliasDiagnostic)
            .WithExpectedDiagnostic(staticDiagnostic)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostics_WhenUsingArrayPredicateMethods()
    {
        var sourceFile = SourceFile.CSharp("""
            using System;

            public class Program
            {
                public bool HasMatch(int[] values) => Array.Exists(values, value => value > 0);
                public bool AllMatch(int[] values) => Array.TrueForAll(values, value => value > 0);
                public int FindFirstMatch(int[] values) => Array.Find(values, value => value > 0);
                public int FindLastMatch(int[] values) => Array.FindLast(values, value => value > 0);
                public int[] FindMatches(int[] values) => Array.FindAll(values, value => value > 0);
            }
            """);

        await GeneratorTest
            .WithSource(sourceFile)
            .WithExpectedDiagnostic(Diagnostic(DoNotUseArrayStaticMethodsWhereLinqIsApplicable.Descriptor)
                .WithArguments("Exists")
                .WithSpan(sourceFile.FilePath, startLine: 5, startColumn: 43, endLine: 5, endColumn: 83))
            .WithExpectedDiagnostic(Diagnostic(DoNotUseArrayStaticMethodsWhereLinqIsApplicable.Descriptor)
                .WithArguments("TrueForAll")
                .WithSpan(sourceFile.FilePath, startLine: 6, startColumn: 43, endLine: 6, endColumn: 87))
            .WithExpectedDiagnostic(Diagnostic(DoNotUseArrayStaticMethodsWhereLinqIsApplicable.Descriptor)
                .WithArguments("Find")
                .WithSpan(sourceFile.FilePath, startLine: 7, startColumn: 48, endLine: 7, endColumn: 86))
            .WithExpectedDiagnostic(Diagnostic(DoNotUseArrayStaticMethodsWhereLinqIsApplicable.Descriptor)
                .WithArguments("FindLast")
                .WithSpan(sourceFile.FilePath, startLine: 8, startColumn: 47, endLine: 8, endColumn: 89))
            .WithExpectedDiagnostic(Diagnostic(DoNotUseArrayStaticMethodsWhereLinqIsApplicable.Descriptor)
                .WithArguments("FindAll")
                .WithSpan(sourceFile.FilePath, startLine: 9, startColumn: 47, endLine: 9, endColumn: 88))
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldNotReportDiagnostic_WhenCallingOtherMethods()
    {
        var sourceFile = SourceFile.CSharp("""
            using System;

            public class Program
            {
                public string[] Convert(int[] values) => Array.ConvertAll(values, value => value.ToString());
                public bool HasPositiveValues(int[] values) => Array.Exists(values, value => value > 0);
                public int FindOneIndex(int[] values) => System.Array.IndexOf(values, 1);
            }

            public static class Array
            {
                public static TResult[] ConvertAll<TInput, TResult>(TInput[] values, Func<TInput, TResult> converter)
                    => System.Array.Empty<TResult>();

                public static bool Exists<T>(T[] values, Predicate<T> predicate) => false;
            }
            """);

        await GeneratorTest
            .WithSource(sourceFile)
            .Build()
            .RunAsync();
    }
}
