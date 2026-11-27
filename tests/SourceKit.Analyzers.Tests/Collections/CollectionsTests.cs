using Microsoft.CodeAnalysis.Testing;
using SourceKit.Analyzers.Collections;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.Collections;

public class CollectionsTests : GeneratorTestBase<DictionaryKeyTypeMustImplementEquatableAnalyzer>
{
    [Fact]
    public async Task DictionaryKeyType_ShouldReportDiagnostic_WhenTypeIsNotImplementEquatable()
    {
        var sourceFile = SourceFile.CSharp("""
            using System.Collections.Generic;

            namespace SourceKit.Analyzers.Collections.Samples.Dictionary;

            public class KeyTypeDoesNotImplementEquatable
            {
                public Dictionary<object, int> Sample { get; set; } = new();
            }
            """);

        DiagnosticResult diagnostic = Diagnostic(DictionaryKeyTypeMustImplementEquatableAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 7, 12)
            .WithArguments("KeyTypeDoesNotImplementEquatable");

        await GeneratorTest
            .WithSource(sourceFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task DictionaryKeyType_ShouldNotReportDiagnostic_WhenKeyIsString()
    {
        var sourceFile = SourceFile.CSharp("""
            using System.Collections.Generic;

            namespace SourceKit.Analyzers.Collections.Samples.Dictionary;

            public class DictionaryStringString
            {
                public Dictionary<string, string> Dict { get; set; } = new();
            }
            """);

        await GeneratorTest
            .WithSource(sourceFile)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task DictionaryCustomKeyType_ShouldReportDiagnostic_WhenTypeImplementsOtherEquatable()
    {
        var sourceFile = SourceFile.CSharp("""
            using System;
            using System.Collections.Generic;

            namespace SourceKit.Analyzers.Collections.Samples.Dictionary;

            public class CustomKeyTypeImplementsOtherEquatable
            {
                class KeyType : IEquatable<int>
                {
                    public bool Equals(int other)
                    {
                        throw new NotImplementedException();
                    }
                }

                class Sample
                {
                    public static Dictionary<KeyType, string> fjdkfj { get; } = new();
                }
            }
            """);

        DiagnosticResult diagnostic = Diagnostic(DictionaryKeyTypeMustImplementEquatableAnalyzer.Descriptor)
            .WithLocation(sourceFile.FilePath, 18, 23)
            .WithArguments("CustomKeyTypeImplementsOtherEquatable");

        await GeneratorTest
            .WithSource(sourceFile)
            .WithExpectedDiagnostic(diagnostic)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task DictionaryKeyType_ShouldNotReportDiagnostic_WhenTypeImplementsEquatable()
    {
        var sourceFile = SourceFile.CSharp("""
            using System.Collections.Generic;

            namespace SourceKit.Analyzers.Collections.Samples.Dictionary;

            public class KeyTypeImplementsEquatable
            {
                public Dictionary<int, string> Sample { get; set; } = new();
            }
            """);

        await GeneratorTest
            .WithSource(sourceFile)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task DictionaryCustomKeyType_ShouldNotReportDiagnostic_WhenTypeImplementsEquatable()
    {
        var customKeySourceFile = SourceFile.CSharp("""
            using System.Collections.Generic;

            namespace SourceKit.Analyzers.Collections.Samples.Dictionary;

            public class CustomKeyTypeImplementsEquatable
            {
                public Dictionary<EquatableType, string> Custom { get; set; } = new();
            }
            """);

        var equatableSourceFile = SourceFile.CSharp("""
            using System;

            namespace SourceKit.Analyzers.Collections.Samples.Dictionary;

            public class EquatableType : IEquatable<EquatableType>
            {
                private readonly string _field1;
                private readonly string _field2;

                public EquatableType(string field1, string field2)
                {
                    _field1 = field1;
                    _field2 = field2;
                }

                public bool Equals(EquatableType? other)
                {
                    if (other is null)
                        return false;

                    return other._field1 == _field1 && other._field2 == _field2;
                }
            }
            """);

        await GeneratorTest
            .WithSource(customKeySourceFile)
            .WithSource(equatableSourceFile)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task DictionaryKeyType_ShouldNotReportDiagnostic_WhenTypeIsEmpty()
    {
        var sourceFile = SourceFile.CSharp("""
            using System;
            using System.Collections.Generic;

            namespace SourceKit.Analyzers.Collections.Samples.Dictionary;

            public class EmptyKeyType
            {
                private Type _dictionary = typeof(Dictionary<,>);
            }
            """);

        await GeneratorTest
            .WithSource(sourceFile)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task DictionaryInheritedCustomKeyType_ShouldNotReportDiagnostic_WhenTypeImplementsEquatable()
    {
        var sourceFile = SourceFile.CSharp("""
            using System;
            using System.Collections.Generic;

            namespace SourceKit.Analyzers.Collections.Samples.Dictionary;

            public class InheritedCustomKeyTypeImplementsEquatable
            {
                class Base : IEquatable<Base>
                {
                    public bool Equals(Base? other)
                    {
                        throw new NotImplementedException();
                    }
                }

                class Derived : Base {}

                static class Helper
                {
                    public static Dictionary<Derived, string> Dict { get; } = new();
                }
            }
            """);

        await GeneratorTest
            .WithSource(sourceFile)
            .Build()
            .RunAsync();
    }

    [Fact]
    public async Task DictionaryInheritedCustomKeyType_ShouldNotReportDiagnostic_WhenKeyTypeIsEnum()
    {
        var sourceFile = SourceFile.CSharp("""
            using System.Collections.Generic;

            namespace SourceKit.Analyzers.Collections.Samples.Dictionary;

            public class EnumKeyDictionary
            {
                private readonly Dictionary<CustomEnumKey, string> _dictionary;

                public EnumKeyDictionary(Dictionary<CustomEnumKey, string> dictionary)
                {
                    _dictionary = dictionary;
                }
            }

            public enum CustomEnumKey
            {
                Value,
            }
            """);

        await GeneratorTest
            .WithSource(sourceFile)
            .Build()
            .RunAsync();
    }
}
