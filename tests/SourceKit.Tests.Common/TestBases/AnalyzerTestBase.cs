using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;

namespace SourceKit.Tests.Common.TestBases;

public abstract class AnalyzerTestBase<TAnalyzer> : CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>
    where TAnalyzer : DiagnosticAnalyzer, new()
{
    private readonly List<DiagnosticAnalyzer> _analyzers = [new TAnalyzer()];

    protected AnalyzerTestBase()
    {
        ReferenceAssemblies = ReferenceAssemblies.Net.Net90;
    }

    protected sealed override IEnumerable<DiagnosticAnalyzer> GetDiagnosticAnalyzers()
    {
        return _analyzers;
    }

    protected DiagnosticResult Diagnostic(DiagnosticDescriptor descriptor)
    {
        return CSharpAnalyzerVerifier<TAnalyzer, DefaultVerifier>.Diagnostic(descriptor);
    }

    protected SourceFile WithSource(SourceFile file)
    {
        TestState.Sources.Add(file.AsTestSource());
        return file;
    }

    protected void WithAdditionalReference(Assembly assembly)
    {
        TestState.AdditionalReferences.Add(assembly);
    }

    protected void WithExpectedDiagnostic(DiagnosticResult diagnostic)
    {
        ExpectedDiagnostics.Add(diagnostic);
    }

    protected void WithDisabledDiagnostics(params string[] diagnosticIds)
    {
        DisabledDiagnostics.AddRange(diagnosticIds);
    }

    protected void WithSourceGenerator(IIncrementalGenerator generator)
    {
        ApplyGenerator(generator);
    }

    protected void ClearAnalyzers()
    {
        _analyzers.Clear();
    }

    protected void AddAnalyzer(DiagnosticAnalyzer analyzer)
    {
        _analyzers.Add(analyzer);
    }

    private void ApplyGenerator(IIncrementalGenerator generator)
    {
        var workspace = new AdhocWorkspace();
        _ = typeof(Microsoft.CodeAnalysis.CSharp.Formatting.CSharpFormattingOptions);

        Solution solution = workspace.CurrentSolution;
        var projectId = ProjectId.CreateNewId();

        solution = solution.AddProject(
            projectId,
            "project",
            "project",
            LanguageNames.CSharp);

        solution = TestState.Sources.Aggregate(
            solution,
            (current, source) => current.AddDocument(
                DocumentId.CreateNewId(projectId),
                name: source.filename,
                text: source.content));

        IEnumerable<MetadataReference> metadataReferences = TestState.AdditionalReferences
            .Concat(ReferenceAssemblies.ResolveAsync(Language, default).GetAwaiter().GetResult())
            .DistinctBy(x => x.Display);

        Project project = solution.GetProject(projectId)!;
        project = project.WithCompilationOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        project = project.WithMetadataReferences(metadataReferences);

        if (workspace.TryApplyChanges(project.Solution) is false)
            throw new InvalidOperationException("Failed to apply changes to workspace");

        Compilation? compilation = workspace.CurrentSolution.Projects
            .Single()
            .GetCompilationAsync()
            .GetAwaiter()
            .GetResult();

        if (compilation is null)
            throw new InvalidOperationException("Failed to get compilation");

        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);

        driver = driver.RunGeneratorsAndUpdateCompilation(
            compilation,
            out _,
            out _);

        GeneratorDriverRunResult result = driver.GetRunResult();

        IEnumerable<(string HintName, SourceText SourceText)> generatedSources = result.Results
            .SelectMany(x => x.GeneratedSources)
            .Select(x => (x.HintName, x.SourceText));

        TestState.Sources.AddRange(generatedSources);
    }
}
