using System.Text;
using Microsoft.CodeAnalysis.Testing;
using SourceKit.Analyzers.Collections;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.Collections;

public class ConvertListForEachIntoForEachLoopCodeFixTests : CodeFixTestBase<
    ListForEachNotAllowedAnalyzer,
    ConvertListForEachIntoForEachLoopCodeFixProvider>
{
    [Fact]
    public async Task ShouldConvertListForEachWithLambdaBlockIntoForEachLoop_WhenDiagnosticReported()
    {
        var sourceFile = SourceFile.CSharp("""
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
            """);

        var fixedFile = SourceFile.CSharp("""
            using System;
            using System.Collections.Generic;

            namespace SourceKit.Analyzers.Collections.Samples.ListForEachNotAllowed;

            public class ListForEachStatementWithLambdaBlockExample
            {
                public void DoSomething()
                {
                    var a = new List<int> { 1, 2, 3 };

                    foreach (var element in a)
                    {
                        Console.WriteLine(element);
                        Console.WriteLine(element / 2);
                    }
                }
            }
            """);

        DiagnosticResult diagnostic = Diagnostic(ListForEachNotAllowedAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 12, 9)
            .WithMessage(string.Format(ListForEachNotAllowedAnalyzer.Format));

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldConvertListForEachWithLambdaExpressionIntoForEachLoop_WhenDiagnosticReported()
    {
        var sourceFile = SourceFile.CSharp("""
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
            """);

        var fixedFile = SourceFile.CSharp("""
            using System.Collections.Generic;

            namespace SourceKit.Analyzers.Collections.Samples.ListForEachNotAllowed;

            public class ListForEachStatementWithLambdaExpressionExample
            {
                public List<int> DoSomething()
                {
                    var a = new List<int> { 10, 20, 30 };
                    var result = new List<int>();

                    foreach (var element in a)
                    {
                        result.Add(element / 2);
                    }

                    return result;
                }
            }
            """);

        DiagnosticResult diagnostic = Diagnostic(ListForEachNotAllowedAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 12, 9)
            .WithMessage(string.Format(ListForEachNotAllowedAnalyzer.Format));

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldConvertListForEachWithMemberAccessExpressionIntoForEachLoop_WhenDiagnosticReported()
    {
        var sourceFile = SourceFile.CSharp("""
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
            """);

        var fixedFile = SourceFile.CSharp("""
            using System;
            using System.Collections.Generic;

            namespace SourceKit.Analyzers.Collections.Samples.ListForEachNotAllowed;

            public class ListForEachStatementWithMemberAccessExpressionExample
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
            """);

        DiagnosticResult diagnostic = Diagnostic(ListForEachNotAllowedAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 12, 9)
            .WithMessage(string.Format(ListForEachNotAllowedAnalyzer.Format));

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldConvertListForEachWithMethodLinkIntoForEachLoop_WhenDiagnosticReported()
    {
        var sourceFile = SourceFile.CSharp("""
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
            """);

        var fixedFile = SourceFile.CSharp("""
            using System.Collections.Generic;

            namespace SourceKit.Analyzers.Collections.Samples.ListForEachNotAllowed;

            public class ListForEachStatementWithMethodLinkExample
            {
                private readonly List<int> _list = new();

                public void DoSomething()
                {
                    var a = new List<int> { 13, 21, 32 };

                    foreach (var element in a)
                    {
                        AddToPrivateList(element);
                    }
                }

                private void AddToPrivateList(int element)
                {
                    _list.Add(element * 10);
                }
            }
            """);

        DiagnosticResult diagnostic = Diagnostic(ListForEachNotAllowedAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 13, 9)
            .WithMessage(string.Format(ListForEachNotAllowedAnalyzer.Format));

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }
}
