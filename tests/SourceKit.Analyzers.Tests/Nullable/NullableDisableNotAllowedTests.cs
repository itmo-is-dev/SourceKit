using SourceKit.Analyzers.Nullable;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.Nullable;

public class NullableDisableNotAllowedTests : GeneratorTestBase<NullableDisableNotAllowedAnalyzer>
{
    [Fact]
    public async Task ShouldReportDiagnostic_WhenNullableDisableIsUsed()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
            #nullable disable

            namespace SourceKit.Analyzers.Nullable.Samples.NullableDisableNotAllowed;

            public class NullableDisable
            {

            }
            """));

        WithExpectedDiagnostic(Diagnostic(NullableDisableNotAllowedAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 1, 1));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportNoDiagnostic_WhenNullableEnableIsUsed()
    {
        WithSource(SourceFile.CSharp("""
            #nullable enable

            namespace SourceKit.Analyzers.Nullable.Samples.NullableDisableNotAllowed;

            public class NullableEnable
            {

            }
            """));

        await RunAsync();
    }

    [Fact]
    public async Task NullableDisableNotAllowed_ShouldReport2Diagnostics_WhenNullableDisableIsUsedTwice()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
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
            """));

        WithExpectedDiagnostic(Diagnostic(NullableDisableNotAllowedAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 1, 1));

        WithExpectedDiagnostic(Diagnostic(NullableDisableNotAllowedAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 18, 21));

        await RunAsync();
    }
}