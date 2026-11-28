using SourceKit.Analyzers.Collections;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.Collections;

public class ListForEachNotAllowedTests : GeneratorTestBase<ListForEachNotAllowedAnalyzer>
{
    [Fact]
    public async Task ShouldReportNoDiagnostic_WhenNoListForEachExpressionsPresent()
    {
        WithSource(SourceFile.CSharp("""
            using System;
            using System.Collections.Generic;

            namespace SourceKit.Analyzers.Collections.Samples.ListForEachNotAllowed;

            public class NoListForEachStatementExample
            {
                public void DoSomething()
                {
                    var a = new List<int> { 1, 2, 3 };

                    foreach (var element in a)
                    {
                        Console.WriteLine(element);
                    }
                }
            }
            """));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenClassMethodContainsListForEachStatementWithLambdaBlock()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            using System;
            using System.Collections.Generic;

            namespace SourceKit.Analyzers.Collections.Samples.ListForEachNotAllowed;

            public class ListForEachStatementWithLambdaBlockExample
            {
                public void DoSomething()
                {
                    var a = new List<int> { 1, 2, 3 };

                    a.ForEach(element =>
                    {
                        Console.WriteLine(element);
                        Console.WriteLine(element / 2);
                    });
                }
            }
            """));

        WithExpectedDiagnostic(Diagnostic(ListForEachNotAllowedAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 12, 9)
            .WithMessage(string.Format(ListForEachNotAllowedAnalyzer.Format)));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenClassMethodContainsListForEachStatementWithLambdaExpression()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            using System.Collections.Generic;

            namespace SourceKit.Analyzers.Collections.Samples.ListForEachNotAllowed;

            public class ListForEachStatementWithLambdaExpressionExample
            {
                public List<int> DoSomething()
                {
                    var a = new List<int> { 10, 20, 30 };
                    var result = new List<int>();

                    a.ForEach(element => result.Add(element / 2));

                    return result;
                }
            }
            """));

        WithExpectedDiagnostic(Diagnostic(ListForEachNotAllowedAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 12, 9)
            .WithMessage(string.Format(ListForEachNotAllowedAnalyzer.Format)));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenClassMethodContainsListForEachStatementWithMemberAccessExpression()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            using System;
            using System.Collections.Generic;

            namespace SourceKit.Analyzers.Collections.Samples.ListForEachNotAllowed;

            public class ListForEachStatementWithMemberAccessExpressionExample
            {
                public void DoSomething()
                {
                    var a = new List<int> { 1, 2, 3 };

                    a.ForEach(Console.WriteLine);
                }
            }
            """));

        WithExpectedDiagnostic(Diagnostic(ListForEachNotAllowedAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 12, 9)
            .WithMessage(string.Format(ListForEachNotAllowedAnalyzer.Format)));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenClassMethodContainsListForEachStatementWithMethodLink()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            using System.Collections.Generic;

            namespace SourceKit.Analyzers.Collections.Samples.ListForEachNotAllowed;

            public class ListForEachStatementWithMethodLinkExample
            {
                private readonly List<int> _list = new();

                public void DoSomething()
                {
                    var a = new List<int> { 13, 21, 32 };

                    a.ForEach(AddToPrivateList);
                }

                private void AddToPrivateList(int element)
                {
                    _list.Add(element * 10);
                }
            }
            """));

        WithExpectedDiagnostic(Diagnostic(ListForEachNotAllowedAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 13, 9)
            .WithMessage(string.Format(ListForEachNotAllowedAnalyzer.Format)));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenClassMethodContainsSeveralListForEachExpressions()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            using System;
            using System.Collections.Generic;

            namespace SourceKit.Analyzers.Collections.Samples.ListForEachNotAllowed;

            public class ListForEachStatementComplexExample
            {
                private readonly List<int> _list = new();

                public List<int> DoSomething()
                {
                    var a = new List<int> { 1, 2, 3 };
                    var result = new List<int>();

                    a.ForEach(element => result.Add(element * 123123));
                    a.ForEach(element =>
                    {
                        result.Add(element * 123123);
                        Console.WriteLine(element);
                    });
                    result.ForEach(Console.WriteLine);
                    a.ForEach(AddToPrivateList);

                    return result;
                }

                private void AddToPrivateList(int element)
                {
                    _list.Add(element * 2);
                }
            }
            """));

        WithExpectedDiagnostic(Diagnostic(ListForEachNotAllowedAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 15, 9)
            .WithMessage(string.Format(ListForEachNotAllowedAnalyzer.Format)));

        WithExpectedDiagnostic(Diagnostic(ListForEachNotAllowedAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 16, 9)
            .WithMessage(string.Format(ListForEachNotAllowedAnalyzer.Format)));

        WithExpectedDiagnostic(Diagnostic(ListForEachNotAllowedAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 21, 9)
            .WithMessage(string.Format(ListForEachNotAllowedAnalyzer.Format)));

        WithExpectedDiagnostic(Diagnostic(ListForEachNotAllowedAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 22, 9)
            .WithMessage(string.Format(ListForEachNotAllowedAnalyzer.Format)));

        await RunAsync();
    }
}
