using Microsoft.CodeAnalysis.Testing;
using SourceKit.Analyzers.Nullable;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.Nullable;

public class NullableDisableNotAllowedTests : GeneratorTestBase<NullableDisableNotAllowedAnalyzer>
{
    [Fact]
    public async Task ShouldReportDiagnostic_WhenNullableDisableIsUsed()
    {
        var sourceFile = SourceFile.CSharp("""
            #nullable disable

            namespace SourceKit.Analyzers.Nullable.Samples.NullableDisableNotAllowed;

            public class NullableDisable
            {

            }
            """);

        DiagnosticResult diagnostic = Diagnostic(NullableDisableNotAllowedAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 1, 1);

        await GeneratorTest
            .WithSource(sourceFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task ShouldReportNoDiagnostic_WhenNullableEnableIsUsed()
    {
        var sourceFile = SourceFile.CSharp("""
            #nullable enable

            namespace SourceKit.Analyzers.Nullable.Samples.NullableDisableNotAllowed;

            public class NullableEnable
            {

            }
            """);

        await GeneratorTest
            .WithSource(sourceFile)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task NullableDisableNotAllowed_ShouldReport2Diagnostics_WhenNullableDisableIsUsedTwice()
    {
        var sourceFile = SourceFile.CSharp("""
            #nullable disable
            using System;

            namespace SourceKit.Analyzers.Nullable.Samples.NullableDisableNotAllowed
            {
                public class MultipleNestedNullableDisable
                {
                    private static void TestFunc(string text)
                    {
                        Console.WriteLine(text);
                    }

                    private class Program
                    {
                        private static void Main(string[] args)
                        {
                            var testClass = new MultipleNestedNullableDisable();
                                #nullable disable
                            TestFunc("Hello, Roslyn!");
                        }
                    }
                }
            }
            """);

        DiagnosticResult diagnostic1 = Diagnostic(NullableDisableNotAllowedAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 1, 1);

        DiagnosticResult diagnostic2 = Diagnostic(NullableDisableNotAllowedAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 18, 21);

        await GeneratorTest
            .WithSource(sourceFile)
            .WithExpectedDiagnostic(diagnostic1)
            .WithExpectedDiagnostic(diagnostic2)
            .Build()
            .RunAsync();
    }
}