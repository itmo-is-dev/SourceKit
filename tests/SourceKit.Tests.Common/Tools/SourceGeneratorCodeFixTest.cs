using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace SourceKit.Tests.Common.Tools;

public sealed class SourceGeneratorCodeFixTest<TGenerator, TCodeFixProvider>
    : CSharpCodeFixTest<NoopDiagnosticAnalyzer, TCodeFixProvider, DefaultVerifier>
    where TGenerator : IIncrementalGenerator, new()
    where TCodeFixProvider : CodeFixProvider, new()
{
    public SourceGeneratorCodeFixTest()
    {
        SolutionTransforms.Add(static (solution, projectId) =>
        {
            Project project = solution.GetProject(projectId)!;

            if (project.CompilationOptions is not CSharpCompilationOptions options)
                return solution;

            project = project.WithCompilationOptions(options.WithNullableContextOptions(NullableContextOptions.Enable));

            return project.Solution;
        });
    }

    protected override IEnumerable<Type> GetSourceGenerators()
    {
        yield return typeof(TGenerator);
    }
}
