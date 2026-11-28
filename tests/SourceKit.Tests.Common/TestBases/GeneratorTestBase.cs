using System.Reflection;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace SourceKit.Tests.Common.TestBases;

public abstract class GeneratorTestBase<TGenerator> : CSharpSourceGeneratorTest<TGenerator, DefaultVerifier>
    where TGenerator : IIncrementalGenerator, new()
{
    protected GeneratorTestBase()
    {
        ReferenceAssemblies = ReferenceAssemblies.Net.Net90;
        CompilerDiagnostics = CompilerDiagnostics.All;
        DisabledDiagnostics.Add("CS1591");
        DisabledDiagnostics.Add("CS8019");

        SolutionTransforms.Add(
            static (solution, projectId) =>
            {
                Project project = solution.GetProject(projectId)!;

                if (project.CompilationOptions is not CSharpCompilationOptions options)
                    return solution;

                project = project.WithCompilationOptions(options.WithNullableContextOptions(NullableContextOptions.Enable));

                return project.Solution;
            });
    }

    protected DiagnosticResult Diagnostic(DiagnosticDescriptor descriptor) => new(descriptor);

    protected SourceFile WithSource(SourceFile file)
    {
        TestState.Sources.Add(file.AsTestSource());

        return file;
    }

    protected void WithSources(IEnumerable<SourceFile> files)
    {
        TestState.Sources.AddRange(files.Select(static file => file.AsTestSource()));
    }

    protected void WithGeneratedSource(SourceFile file)
    {
        TestState.GeneratedSources.Add(file.AsGeneratorSource<TGenerator>());
    }

    protected void WithAdditionalReference(Assembly assembly)
    {
        TestState.AdditionalReferences.Add(assembly);
    }

    protected void WithExpectedDiagnostic(DiagnosticResult diagnostic)
    {
        TestState.ExpectedDiagnostics.Add(diagnostic);
    }

    protected void WithDisabledDiagnostics(params string[] diagnosticIds)
    {
        DisabledDiagnostics.AddRange(diagnosticIds);
    }

    protected Task RunWithCacheVerificationAsync(params SourceFile[] modifiedSources)
    {
        return SourceGeneratorTestExtensions.RunWithCacheVerificationAsync(this, modifiedSources);
    }

    protected Task RunWithTrackedStepsCacheVerificationAsync(string[] trackedSteps, params SourceFile[] modifiedSources)
    {
        return SourceGeneratorTestExtensions.RunWithTrackedStepsCacheVerificationAsync(this, trackedSteps, modifiedSources);
    }
}

public static class SourceGeneratorTestExtensions
{
    public static Task RunWithCacheVerificationAsync<TGenerator>(
        this CSharpSourceGeneratorTest<TGenerator, DefaultVerifier> test,
        params SourceFile[] modifiedSources)
        where TGenerator : IIncrementalGenerator, new()
    {
        return test.RunWithCacheVerificationAsync(trackedSteps: [], modifiedSources);
    }

    public static Task RunWithTrackedStepsCacheVerificationAsync<TGenerator>(
        this CSharpSourceGeneratorTest<TGenerator, DefaultVerifier> test,
        string[] trackedSteps,
        params SourceFile[] modifiedSources)
        where TGenerator : IIncrementalGenerator, new()
    {
        return test.RunWithCacheVerificationAsync(trackedSteps, modifiedSources);
    }

    private static async Task RunWithCacheVerificationAsync<TGenerator>(
        this CSharpSourceGeneratorTest<TGenerator, DefaultVerifier> test,
        string[] trackedSteps,
        SourceFile[] modifiedSources)
        where TGenerator : IIncrementalGenerator, new()
    {
        await test.RunAsync();

        var compilation = CSharpCompilation.Create(
            "TestAssembly",
            test.TestState.Sources.Select(source => CSharpSyntaxTree.ParseText(source.content)),
            test.TestState.AdditionalReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithNullableContextOptions(NullableContextOptions.Enable));

        IEnumerable<SyntaxTree> cloneSources = test.TestState.Sources
            .Where(source => modifiedSources.Any(modifiedSource => modifiedSource.Name == source.filename) is false)
            .Concat(modifiedSources.Select(source => source.AsTestSource()))
            .Select(source => CSharpSyntaxTree.ParseText(source.Item2));

        var compilationClone = CSharpCompilation.Create(
            "TestAssembly",
            cloneSources,
            test.TestState.AdditionalReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary).WithNullableContextOptions(NullableContextOptions.Enable));

        var driverOptions = new GeneratorDriverOptions(
            disabledOutputs: IncrementalGeneratorOutputKind.None,
            trackIncrementalGeneratorSteps: true);

        var driver = CSharpGeneratorDriver.Create([new TGenerator().AsSourceGenerator()], driverOptions: driverOptions);

        GeneratorDriver dirtyDriver = driver.RunGenerators(compilation);

        GeneratorDriver incrementedDriver = dirtyDriver.RunGenerators(compilationClone);
        GeneratorDriverRunResult incrementedResult = incrementedDriver.GetRunResult();

        IEnumerable<(IncrementalGeneratorRunStep step, object Value, IncrementalStepRunReason Reason)> outputs = incrementedResult.Results[0]
            .TrackedOutputSteps
            .SelectMany(step => step.Value)
            .Where(step => trackedSteps is [] || trackedSteps.Contains(step.Name))
            .SelectMany(step => step.Outputs, (step, output) => (step, output.Value, output.Reason));

        foreach (var (step, value, reason) in outputs)
        {
            reason
                .Should()
                .BeOneOf(
                    [IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged],
                    "Step '{0}' had unexpected reason {1}, value = {2}",
                    step.Name,
                    reason,
                    value);
        }
    }
}
