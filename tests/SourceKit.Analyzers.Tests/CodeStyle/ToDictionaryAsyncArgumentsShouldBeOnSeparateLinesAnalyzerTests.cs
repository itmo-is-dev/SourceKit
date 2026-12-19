using SourceKit.Analyzers.CodeStyle;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.CodeStyle;

public sealed class ToDictionaryAsyncArgumentsShouldBeOnSeparateLinesAnalyzerTests
    : GeneratorTestBase<ToDictionaryAsyncArgumentsShouldBeOnSeparateLinesAnalyzer>
{
    public static SourceFile GetExtensions() => SourceFile.CSharp("""
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Threading;
        using System.Threading.Tasks;

        public static class DictionaryExtensions
        {
            public static Task<Dictionary<TKey, TValue>> ToDictionaryAsync<TSource, TKey, TValue>(
                this IEnumerable<TSource> source,
                Func<TSource, TKey> keySelector,
                Func<TSource, TValue> valueSelector,
                CancellationToken cancellationToken = default) where TKey : notnull
                => throw new NotImplementedException();

            public static Task<Dictionary<TKey, TValue>> ToDictionaryAsync<TSource, TKey, TValue>(
                this IQueryable<TSource> source,
                Func<TSource, TKey> keySelector,
                Func<TSource, TValue> elementSelector,
                IEqualityComparer<TKey>? comparer,
                CancellationToken cancellationToken) where TKey : notnull
                => throw new NotImplementedException();
        }
        """);

    [Fact]
    public async Task ShouldReportDiagnostic_ForExplicitSelectorsAndCancellationToken()
    {
        WithSource(GetExtensions());

        SourceFile source = WithSource(SourceFile.CSharp("""
            using System.Linq;
            using System.Threading;

            public class Program
            {
                public void Run(int[] source, CancellationToken token)
                {
                    _ = source.ToDictionaryAsync(x => x, x => x, token);
                    _ = source.ToDictionaryAsync(cancellationToken: token, valueSelector: x => x, keySelector: x => x);
                    _ = DictionaryExtensions.ToDictionaryAsync(source.AsQueryable(), x => x, x => x, null, token);
                }
            }
            """));

        WithExpectedDiagnostic(Diagnostic(ToDictionaryAsyncArgumentsShouldBeOnSeparateLinesAnalyzer.Descriptor)
            .WithSpan(source.FilePath, startLine: 8, startColumn: 37, endLine: 8, endColumn: 38));

        WithExpectedDiagnostic(Diagnostic(ToDictionaryAsyncArgumentsShouldBeOnSeparateLinesAnalyzer.Descriptor)
            .WithSpan(source.FilePath, startLine: 9, startColumn: 37, endLine: 9, endColumn: 38));

        WithExpectedDiagnostic(Diagnostic(ToDictionaryAsyncArgumentsShouldBeOnSeparateLinesAnalyzer.Descriptor)
            .WithSpan(source.FilePath, startLine: 10, startColumn: 51, endLine: 10, endColumn: 52));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldNotReportDiagnostic_WhenArgumentOmittedOrOnSeparateLines()
    {
        WithSource(GetExtensions());
        WithSource(SourceFile.CSharp("""
            using System.Threading;

            public class Program
            {
                public void Run(int[] source, CancellationToken token)
                {
                    _ = source.ToDictionaryAsync(x => x, x => x);
                    _ = source.ToDictionaryAsync(
                        x => x,
                        x => x,
                        token);
                    _ = source.ToDictionaryAsync(
                        x => x
                        , x => x
                        , token);
                }
            }
            """));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldNotReportDiagnostic_ForUnrelatedMethodWithSameNameAndParameters()
    {
        WithSource(SourceFile.CSharp("""
            using System;
            using System.Threading;
            using System.Threading.Tasks;

            public class Program
            {
                public void Run(CancellationToken token)
                {
                    _ = ToDictionaryAsync(x => x, x => x, token);
                }

                public Task<int> ToDictionaryAsync(Func<int, int> keySelector, Func<int, int> valueSelector, CancellationToken cancellationToken)
                    => Task.FromResult(0);
            }
            """));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldNotReportDiagnostic_WhenArgumentsContainDirectives()
    {
        WithSource(GetExtensions());
        WithSource(SourceFile.CSharp("""
            using System.Threading;

            public class Program
            {
                public void Run(int[] source, CancellationToken token)
                {
                    _ = source.ToDictionaryAsync(x => x, x => x,
            #if true
                        token
            #endif
                        );
                }
            }
            """));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldNotReportDiagnostic_ForGeneratedFile()
    {
        WithSource(GetExtensions());
        WithSource(SourceFile.CSharp("""
            // <auto-generated>
            using System.Threading;

            public class Program
            {
                public void Run(int[] source, CancellationToken token)
                {
                    _ = source.ToDictionaryAsync(x => x, x => x, token);
                }
            }
            """));

        await RunAsync();
    }
}
