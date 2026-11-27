using SourceKit.Analyzers.Nullable;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.Nullable;

public class NullForgivingOperatorNotAllowedTests : GeneratorTestBase<NullForgivingOperatorNotAllowedAnalyzer>
{
    [Fact]
    public async Task ShouldReportDiagnostic_AllVariationsOfNullSuppression()
    {
        var sourceFile = SourceFile.CSharp("""
            namespace SourceKit.Analyzers.Nullable.Samples.NullForgivingOperatorNotAllowed;

            public class JokeExample
            {
                public string? GetJoke(int number)
                {
                    switch (number)
                    {
                        case 1:
                            return "Lol";
                        case 2:
                            return "Kek";
                        case 3:
                            return "Trololo";
                        default:
                            return null;
                    }
                }

                public static JokeExample? GetJokeClass(int number)
                {
                    if (number == 0)
                    {
                        return new JokeExample();
                    }
                    else
                    {
                        return null;
                    }
                }

                public static string GetUpperJoke(int instanceNumber, int jokeNumber)
                {
                    JokeExample jokeInstance = GetJokeClass(instanceNumber)!;

                    string jokeFromInstance = jokeInstance.GetJoke(jokeNumber)!;

                    var jokeFromSequenceNothingNullable = GetJokeClass(instanceNumber)!.GetJoke(jokeNumber)!;
                    var jokeFromSequenceFirstNullable = GetJokeClass(instanceNumber)?.GetJoke(jokeNumber)!;
                    var jokeFromSequenceSecondNullable = GetJokeClass(instanceNumber)!.GetJoke(jokeNumber);

                    string upperJokeFromSequenceNothingNullable = GetJokeClass(instanceNumber)!.GetJoke(jokeNumber)!.ToUpper();
                    string upperJokeFromSequenceFromInstance = jokeInstance.GetJoke(jokeNumber)!.ToUpper();

                    var upperJokeFirstCringeCompilation =
                        GetJokeClass(instanceNumber)!.GetJoke(jokeNumber)!.ToUpper().ToUpper().ToUpper();
                    var upperJokeSecondCringeCompilation =
                        jokeInstance.GetJoke(jokeNumber)!.ToUpper().ToUpper()!.ToUpper();

                    return upperJokeFirstCringeCompilation;
                }
            }
            """);

        await GeneratorTest
            .WithSource(sourceFile)
            .WithExpectedDiagnostic(
                Diagnostic(NullForgivingOperatorNotAllowedAnalyzer.Descriptor)
                    .WithSpan(sourceFile.FilePath, 34, 36, 34, 65))
            .WithExpectedDiagnostic(
                Diagnostic(NullForgivingOperatorNotAllowedAnalyzer.Descriptor)
                    .WithSpan(sourceFile.FilePath, 36, 35, 36, 68))
            .WithExpectedDiagnostic(
                Diagnostic(NullForgivingOperatorNotAllowedAnalyzer.Descriptor)
                    .WithSpan(sourceFile.FilePath, 38, 47, 38, 97))
            .WithExpectedDiagnostic(
                Diagnostic(NullForgivingOperatorNotAllowedAnalyzer.Descriptor)
                    .WithSpan(sourceFile.FilePath, 39, 45, 39, 95))
            .WithExpectedDiagnostic(
                Diagnostic(NullForgivingOperatorNotAllowedAnalyzer.Descriptor)
                    .WithSpan(sourceFile.FilePath, 40, 46, 40, 75))
            .WithExpectedDiagnostic(
                Diagnostic(NullForgivingOperatorNotAllowedAnalyzer.Descriptor)
                    .WithSpan(sourceFile.FilePath, 42, 55, 42, 105))
            .WithExpectedDiagnostic(
                Diagnostic(NullForgivingOperatorNotAllowedAnalyzer.Descriptor)
                    .WithSpan(sourceFile.FilePath, 43, 52, 43, 85))
            .WithExpectedDiagnostic(
                Diagnostic(NullForgivingOperatorNotAllowedAnalyzer.Descriptor)
                    .WithSpan(sourceFile.FilePath, 46, 13, 46, 63))
            .WithExpectedDiagnostic(
                Diagnostic(NullForgivingOperatorNotAllowedAnalyzer.Descriptor)
                    .WithSpan(sourceFile.FilePath, 48, 13, 48, 67))
            .Build()
            .RunAsync();
    }
}
