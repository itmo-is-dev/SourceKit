using Microsoft.CodeAnalysis.Testing;
using SourceKit.Generators.Builder.Analyzers;
using SourceKit.Generators.Builder.Annotations;
using SourceKit.Generators.Builder.Generators;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;
using Xunit;

namespace SourceKit.Generators.Builder.Tests;

public class RequiredValueAnalyzerTests : AnalyzerTestBase<RequiredValueAnalyzer>
{
    [Fact]
    public async Task ShouldProduceError_WhenRequiredValueNotDefined()
    {
        var usageFile = SourceFile.CSharp("""
            using System;
            using SourceKit.Generators.Builder.Annotations;

            namespace SourceKit.Sample.Generators;

            public class UninitializedRequiredValueSample
            {
                public void A()
                {
                    var query = UninitializedRequiredValueSampleQuery.Build(x => x.WithId(Guid.NewGuid()));
                }
            }

            [GenerateBuilder]
            public partial record UninitializedRequiredValueSampleQuery(
                Guid[] Ids,
                [BuilderProperty(BuilderPropertyOptions.Required)] string Value,
                string NotRequiredValue = "aboba");
            """);

        DiagnosticResult diagnostic = Diagnostic(RequiredValueAnalyzer.Descriptor)
            .WithLocation(usageFile.FilePath, 10, 21)
            .WithArguments("Value");

        WithSource(usageFile);
        WithAdditionalReference(typeof(GenerateBuilderAttribute).Assembly);
        WithExpectedDiagnostic(diagnostic);
        WithSourceGenerator(new IncrementalBuilderGenerator());

        await RunAsync();
    }

    [Fact]
    public async Task ShouldProduceNoError_WhenRequiredValueDefined()
    {
        var usageFile = SourceFile.CSharp("""
            using System;
            using SourceKit.Generators.Builder.Annotations;

            namespace SourceKit.Sample.Generators;

            public class InitializedRequiredValueSample
            {
                public void A()
                {
                    var query = InitializedRequiredValueSampleQuery.Build(x => x.WithValue("aboba"));
                }
            }

            [GenerateBuilder]
            public partial record InitializedRequiredValueSampleQuery(
                Guid[] Ids,
                [BuilderProperty(BuilderPropertyOptions.Required)] string Value,
                string NotRequiredValue = "aboba");
            """);

        WithSource(usageFile);
        WithAdditionalReference(typeof(GenerateBuilderAttribute).Assembly);
        WithSourceGenerator(new IncrementalBuilderGenerator());

        await RunAsync();
    }
}
