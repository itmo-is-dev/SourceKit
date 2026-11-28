using Microsoft.CodeAnalysis.Testing;
using SourceKit.Analyzers.Nullable;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.Nullable;

public sealed class UseCorrectNullCheckCodeFixTests
    : CodeFixTestBase<UseCorrectNullCheckAnalyzer, UseCorrectNullCheckCodeFixProvider>
{
    [Fact]
    public async Task ShouldReplaceEqualityWithNullPattern()
    {
        var sourceFile = SourceFile.CSharp("""
            using System;

            public class Program
            {
                public bool CheckText(string? value) => value == null;
                public bool CheckId(Guid? value) => value == null;
            }
            """);

        var fixedSourceFile = SourceFile.CSharp("""
            using System;

            public class Program
            {
                public bool CheckText(string? value) => value is null;
                public bool CheckId(Guid? value) => value is null;
            }
            """);

        DiagnosticResult textDiagnostic = Diagnostic(UseCorrectNullCheckAnalyzer.Descriptor)
            .WithArguments("is null")
            .WithSpan(sourceFile.FilePath, startLine: 5, startColumn: 45, endLine: 5, endColumn: 58);

        DiagnosticResult idDiagnostic = Diagnostic(UseCorrectNullCheckAnalyzer.Descriptor)
            .WithArguments("is null")
            .WithSpan(sourceFile.FilePath, startLine: 6, startColumn: 41, endLine: 6, endColumn: 54);

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedSourceFile)
            .WithExpectedDiagnostic(textDiagnostic)
            .WithExpectedDiagnostic(idDiagnostic)
            .WithIterationNumber(1)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldReplaceReversedInequalityAndPreserveComment()
    {
        var sourceFile = SourceFile.CSharp("""
            public class Program
            {
                public bool Check(object? value) => ((null)) != /* explanation */ value;
            }
            """);

        var fixedSourceFile = SourceFile.CSharp("""
            public class Program
            {
                public bool Check(object? value) => value is /* explanation */ not null;
            }
            """);

        DiagnosticResult diagnostic = Diagnostic(UseCorrectNullCheckAnalyzer.Descriptor)
            .WithArguments("is not null")
            .WithSpan(sourceFile.FilePath, startLine: 3, startColumn: 41, endLine: 3, endColumn: 76);

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedSourceFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldPreservePrecedenceOfCoalescingOperandAndOuterComparison()
    {
        var sourceFile = SourceFile.CSharp("""
            public class Program
            {
                public bool Check(object? left, object? right, bool expected) => expected == ((left ?? right) == null);
            }
            """);

        var fixedSourceFile = SourceFile.CSharp("""
            public class Program
            {
                public bool Check(object? left, object? right, bool expected) => expected == ((left ?? right) is null);
            }
            """);

        DiagnosticResult diagnostic = Diagnostic(UseCorrectNullCheckAnalyzer.Descriptor)
            .WithArguments("is null")
            .WithSpan(sourceFile.FilePath, startLine: 3, startColumn: 83, endLine: 3, endColumn: 106);

        await CodeFixTest
            .WithSource(sourceFile)
            .WithFixedSource(fixedSourceFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldNotOfferCodeFix_WhenEqualityOperatorIsOverloaded()
    {
        var sourceFile = SourceFile.CSharp("""
            public class Program
            {
                public bool Check(Value? value) => value == null;
            }

            public sealed class Value
            {
                public static bool operator ==(Value? left, Value? right) => true;
                public static bool operator !=(Value? left, Value? right) => false;
                public override bool Equals(object? other) => ReferenceEquals(this, other);
                public override int GetHashCode() => base.GetHashCode();
            }
            """);

        DiagnosticResult diagnostic = Diagnostic(UseCorrectNullCheckAnalyzer.Descriptor)
            .WithArguments("is null")
            .WithSpan(sourceFile.FilePath, startLine: 3, startColumn: 40, endLine: 3, endColumn: 53);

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
