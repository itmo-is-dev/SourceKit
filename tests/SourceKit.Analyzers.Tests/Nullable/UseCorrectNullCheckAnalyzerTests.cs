using SourceKit.Analyzers.Nullable;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.Nullable;

public sealed class UseCorrectNullCheckAnalyzerTests : GeneratorTestBase<UseCorrectNullCheckAnalyzer>
{
    [Fact]
    public async Task ShouldReportDiagnostic_WhenEqualityOperatorUsedForNullChecks()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            public class Program
            {
                public bool Check(string? value) => value == null;
            }
            """));

        WithExpectedDiagnostic(Diagnostic(UseCorrectNullCheckAnalyzer.Descriptor)
            .WithArguments("is null")
            .WithSpan(sourceFile.FilePath, startLine: 3, startColumn: 41, endLine: 3, endColumn: 54));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenInequalityOperatorUsedForNotNullChecks()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            public class Program
            {
                public bool Check(string? value) => value != null;
            }
            """));

        WithExpectedDiagnostic(Diagnostic(UseCorrectNullCheckAnalyzer.Descriptor)
            .WithArguments("is not null")
            .WithSpan(sourceFile.FilePath, startLine: 3, startColumn: 41, endLine: 3, endColumn: 54));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenParenthesizedNullIsLeftOperand()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            public class Program
            {
                public bool Check(string? value) => ((null)) == value;
            }
            """));

        WithExpectedDiagnostic(Diagnostic(UseCorrectNullCheckAnalyzer.Descriptor)
            .WithArguments("is null")
            .WithSpan(sourceFile.FilePath, startLine: 3, startColumn: 41, endLine: 3, endColumn: 58));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldNotReportDiagnostic_WhenPatternMatchingUsedForNullChecks()
    {
        WithSource(SourceFile.CSharp("""
            public class Program
            {
                public bool IsMissing(string? value) => value is null;
                public bool IsPresent(string? value) => value is not null;
            }
            """));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldNotReportDiagnostic_WhenNeitherOperandIsNullLiteral()
    {
        WithSource(SourceFile.CSharp("""
            public class Program
            {
                public bool AreEqual(string? left, string? right) => left == right;
                public bool AreDifferent(string? left, string? right) => left != right;
            }
            """));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldNotReportDiagnostic_WhenNullCheckIsInExpressionTree()
    {
        WithSource(SourceFile.CSharp("""
            using System;
            using System.Linq.Expressions;

            public class Program
            {
                public Expression<Func<string?, bool>> Check() => value => value == null;
            }
            """));

        await RunAsync();
    }
}
