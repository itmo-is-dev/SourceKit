using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace SourceKit.Tests.Common;

public readonly partial record struct SourceFile(string Name, string Content, Encoding? Encoding = null)
{
    [GeneratedRegex(
        @"^[ \t]*(?:public|internal)[ \t]+(?:(?:partial|abstract|sealed|static|readonly|ref)[ \t]+)*(?:class|interface|struct|record(?:[ \t]+(?:struct|class))?)[ \t]+(?<typeName>\w+)",
        RegexOptions.Multiline)]
    private static partial Regex FileNameRegex { get; }

    public string FilePath { get; init; } = Name;

    public static async Task<SourceFile> LoadAsync(string path)
    {
        string name = Path.GetFileName(path);
        string content = await File.ReadAllTextAsync(path);

        return new SourceFile(name, content) { FilePath = path };
    }

    public static SourceFile FromContent(string content)
    {
        return new SourceFile(Name: "File.cs", Content: content, Encoding: Encoding.UTF8);
    }

    public static SourceFile CSharp([StringSyntax("csharp")] string content, string fileName = "File")
    {
        string typeName = FileNameRegex.Match(content).Groups["typeName"].Captures.FirstOrDefault()?.Value ?? fileName;
        return new SourceFile(Name: Path.ChangeExtension(typeName, "cs"), Content: content, Encoding: Encoding.UTF8);
    }

    public (string, SourceText) AsTestSource()
    {
        return (FilePath, SourceText.From(Content, Encoding));
    }

    public (Type, string, string) AsGeneratorSource<T>()
        where T : IIncrementalGenerator
    {
        return (typeof(T), Name, Content);
    }
}
