using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using TypeInfo = System.Reflection.TypeInfo;

namespace SourceKit.Tests.Common;

public static class AnalyzerRepository
{
    static AnalyzerRepository()
    {
        _ = Assembly.Load("Microsoft.CodeAnalysis.CSharp.Features");

        TypeInfo[] analyzerTypes = AppDomain.CurrentDomain
            .GetAssemblies()
            .SelectMany(assembly => assembly.DefinedTypes)
            .Where(type => type.IsAssignableTo(typeof(DiagnosticAnalyzer)))
            .Where(type => type.IsAbstract is false)
            .Where(type => type.GetConstructors().Any(ctor => ctor.GetParameters() is []))
            .ToArray();

        DiagnosticAnalyzer[] analyzers = analyzerTypes
            .Select(type => (DiagnosticAnalyzer)Activator.CreateInstance(type)!)
            .ToArray();

        DescriptorsById = analyzers
            .SelectMany(analyzer => analyzer.SupportedDiagnostics)
            .DistinctBy(diagnostic => diagnostic.Id)
            .ToDictionary(diagnostic => diagnostic.Id);

        AnalyzersByDiagnosticId = analyzers
            .SelectMany(analyzer => analyzer.SupportedDiagnostics, (analyzer, diagnostic) => (analyzer, diagnostic))
            .DistinctBy(tuple => tuple.diagnostic.Id)
            .ToDictionary(tuple => tuple.diagnostic.Id, tuple => tuple.analyzer);
    }

    private static readonly Dictionary<string, DiagnosticDescriptor> DescriptorsById;
    private static readonly Dictionary<string, DiagnosticAnalyzer> AnalyzersByDiagnosticId;

    public static DiagnosticDescriptor Descriptor(string id) => DescriptorsById[id];

    public static DiagnosticAnalyzer Analyzer(string diagnosticId) => AnalyzersByDiagnosticId[diagnosticId];
}
