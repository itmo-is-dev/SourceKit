using SourceKit.Analyzers.DependencyInjection;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;
using SourceKit.Tests.Common.Tools;

namespace SourceKit.Analyzers.Tests.DependencyInjection;

public sealed class GetRequiredServiceExplicitTypeSuppressorTests : AnalyzerTestBase<NoopDiagnosticAnalyzer>
{
    [Theory]
    [InlineData("Create<string>()", true)]
    [InlineData("Identity(42)", true)]
    [InlineData("Factory.Create<string>()", true)]
    [InlineData("new Factory().Next().Resolve<string>()", true)]
    [InlineData("new Factory().Next().Read<string>()", true)]
    [InlineData("factory?.Next().Resolve<string>()", true)]
    [InlineData("(Factory.Create<string>())", true)]
    [InlineData("provider.GetRequiredService<string>()", true)]
    [InlineData("provider.GetService<string>()", true)]
    [InlineData("provider.GetService<string>()!", true)]
    [InlineData("Factory.Create<string>().Trim()", false)]
    [InlineData("Factory.Create<string>().Length", false)]
    [InlineData("Factory.GetRequiredService<string>()", false)]
    [InlineData("Factory.CreateArray<string>()", false)]
    [InlineData("Factory.CreatePair<string, int>()", false)]
    [InlineData("Factory.CreateNullable<int>()", false)]
    [InlineData("(object)Factory.Create<string>()", false)]
    [InlineData("factory?.Resolve<string>().Length", false)]
    public async Task ReportSuppressions_ShouldMatchTerminalMethodSignature_WhenInitializerContainsMethodCall(
        string initializer,
        bool isSuppressed)
    {
        // Arrange
        const string diagnosticId = "IDE0008";

        WithSource(SourceFile.CSharp($$"""
            #nullable enable
            using System;

            static class Example
            {
                public static object? Run(Factory? factory, IServiceProvider provider)
                {
                    {|#0:var|} result = {{initializer}};
                    return result;
                }

                private static T Create<T>() => throw new NotImplementedException();
                private static T Identity<T>(T value) => value;
            }

            sealed class Factory
            {
                public static T Create<T>() => throw new NotImplementedException();
                public static string GetRequiredService<T>() => "";
                public static T[] CreateArray<T>() => Array.Empty<T>();
                public static T CreatePair<T, TOther>() => throw new NotImplementedException();
                public static T? CreateNullable<T>() where T : struct => null;
                public Factory Next() => this;
                public T Resolve<T>() => throw new NotImplementedException();
            }

            static class Extensions
            {
                public static T Read<T>(this Factory factory) => factory.Resolve<T>();
                public static T GetRequiredService<T>(this IServiceProvider provider) => throw new NotImplementedException();
                public static T? GetService<T>(this IServiceProvider provider) => default;
            }
            """));

        AddAnalyzer(AnalyzerRepository.Analyzer(diagnosticId));
        AddAnalyzer(new GetRequiredServiceExplicitTypeSuppressor());
        WithDisabledDiagnostics("IDE0160");

        WithExpectedDiagnostic(Diagnostic(AnalyzerRepository.Descriptor(diagnosticId))
            .WithLocation(0)
            .WithIsSuppressed(isSuppressed));

        // Act and assert
        await RunAsync();
    }
}
