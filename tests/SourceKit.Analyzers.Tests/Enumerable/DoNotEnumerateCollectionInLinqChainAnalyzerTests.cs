using SourceKit.Analyzers.Enumerable;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.Enumerable;

public class DoNotEnumerateCollectionInLinqChainAnalyzerTests
    : GeneratorTestBase<DoNotEnumerateCollectionInLinqChainAnalyzer>
{
    [Fact]
    public async Task ShouldNotReportDiagnostics_WhenNoLinqMethodsUsedAfterTerminalMethods()
    {
        WithSource(SourceFile.CSharp("""
            using System;
            using System.Collections.Generic;
            using System.Linq;
            
            public class Program
            {
                static void Main(string[] args)
                {
                    var list = GetItems().Select(x => new List<int>{x}).Select(x => x.First()).ToList();
                }
                static IEnumerable<int> GetItems()
                {
                    return Enumerable.Range(1, 10);
                }
            }
            """));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenLinqMethodUsedAfterToList()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            using System;
            using System.Collections.Generic;
            using System.Linq;
            public class Program
            {
                static void Main(string[] args)
                {
                    var list = GetItems().ToList().Where(x => x > 5);
                }
                static IEnumerable<int> GetItems()
                {
                    return Enumerable.Range(1, 10);
                }
            }
            """));

        WithExpectedDiagnostic(Diagnostic(DoNotEnumerateCollectionInLinqChainAnalyzer.Descriptor)
            .WithLocation(sourceFile.Name, 8, 31)
            .WithArguments("ToList"));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenLinqMethodUsedAfterToLookup()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            using System.Collections.Generic;
            using System.Linq;
            public class Program
            {
                private class Comparer<T> : IEqualityComparer<T>
                {
                    bool IEqualityComparer<T>.Equals(T? x, T? y)
                    {
                        return x!.Equals(y!);
                    }
                    int IEqualityComparer<T>.GetHashCode(T obj)
                    {
                        return obj.GetHashCode();
                    }
                }
                static void Main(string[] args)
                {
                    var list = GetItems().ToLookup(x => x, new Comparer<int>()).Where(x => x.Key > 4);
                }
                static IEnumerable<int> GetItems()
                {
                    return Enumerable.Range(1, 10);
                }
            }
            """));

        WithExpectedDiagnostic(Diagnostic(DoNotEnumerateCollectionInLinqChainAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 18, 31)
            .WithArguments("ToLookup"));

        WithDisabledDiagnostics("CS8602");

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenLinqMethodUsedAfterToArray()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            using System;
            using System.Collections.Generic;
            using System.Linq;
            public class Program
            {
                static void Main(string[] args)
                {
                    var list = GetItems().ToArray().Where(x => x > 5);
                }
                static IEnumerable<int> GetItems()
                {
                    return Enumerable.Range(1, 10);
                }
            }
            """));

        WithExpectedDiagnostic(Diagnostic(DoNotEnumerateCollectionInLinqChainAnalyzer.Descriptor)
            .WithLocation(sourceFile.Name, 8, 31)
            .WithArguments("ToArray"));

        await RunAsync();
    }
}
