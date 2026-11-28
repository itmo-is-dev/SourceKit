using SourceKit.Analyzers.Members;
using SourceKit.Tests.Common;
using SourceKit.Tests.Common.TestBases;

namespace SourceKit.Analyzers.Tests.Members;

public class DeclarationCouldBeConvertedToPropertyTests : GeneratorTestBase<
    FieldCouldBeConverterToPropertyAnalyzer>
{
    public DeclarationCouldBeConvertedToPropertyTests()
    {
        WithDisabledDiagnostics("CS0649", "CS8618", "CS0169");
    }

    [Fact]
    public async Task ShouldReportNoDiagnostic_WhenPublicPropertyDeclared()
    {
        WithSource(SourceFile.CSharp("""
        public class PublicProperty
        {
            public string Field { get; set; }
        }
        """));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportNoDiagnostic_WhenPrivateFieldWithNoGetterAndSetterDeclared()
    {
        WithSource(SourceFile.CSharp("""
        public class PrivateFieldWithoutMethods
        {
            private string test;
        
            public string GetTest()
            {
                return "test";
            }
        }
        """));

        await RunAsync();
    }

    [Theory]
    [InlineData("=> _field;")]
    [InlineData("{ return _field; }")]
    public async Task ShouldReportNoDiagnostic_WhenToStringOverrideReturnsField(string methodBody)
    {
        WithSource(SourceFile.CSharp($$"""
        public class ToStringOverride
        {
            private readonly string _field = "value";

            public override string ToString() {{methodBody}}
        }
        """));

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenToStringOverloadReturnsField()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
        public class ToStringOverload
        {
            private readonly string _field = "value";

            public string ToString(string format) => _field;
        }
        """));

        WithExpectedDiagnostic(
            Diagnostic(FieldCouldBeConverterToPropertyAnalyzer.Descriptor)
                .WithLocation(sourceFile.FilePath, line: 5, column: 5)
                .WithLocation(sourceFile.FilePath, line: 3, column: 29)
                .WithArguments("_field")
        );

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenPrivateFieldWithGetterAndSetterDeclared()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
        public class OneField
        {
            private string _field = "10";
        
            public string GetField()
            {
                return _field;
            }
        
            public void SetField(string value)
            {
                _field = value;
            }
        }
        """));

        WithExpectedDiagnostic(
            Diagnostic(FieldCouldBeConverterToPropertyAnalyzer.Descriptor)
                .WithLocation(sourceFile.FilePath, line: 5, column: 5)
                .WithLocation(sourceFile.FilePath, line: 3, column: 20)
                .WithArguments("_field")
        );

        WithExpectedDiagnostic(
            Diagnostic(FieldCouldBeConverterToPropertyAnalyzer.Descriptor)
                .WithLocation(sourceFile.FilePath, line: 10, column: 5)
                .WithLocation(sourceFile.FilePath, line: 3, column: 20)
                .WithArguments("_field")
        );

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenFieldHasUnderscorePrefix()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
        public class UnderscoreNameField
        {
            private readonly string _field;
        
            public string GetField()
            {
                return _field;
            }
        }
        """));

        WithExpectedDiagnostic(
            Diagnostic(FieldCouldBeConverterToPropertyAnalyzer.Descriptor)
                .WithLocation(sourceFile.FilePath, 5, 5)
                .WithLocation(sourceFile.FilePath, 3, 29)
                .WithArguments("_field")
        );

        await RunAsync();
    }

    [Fact]
    public async Task ShouldReportDiagnostic_WhenGetterAndSetterMethodsHasExpressionBody()
    {
        SourceFile sourceFile = WithSource(SourceFile.CSharp("""
        public class ExpressionBodyMethodsField
        {
            private string field;
        
            public string GetField() => field;
        
            protected internal void SetField(string value) => field = value;
        }
        """));

        WithExpectedDiagnostic(
            Diagnostic(FieldCouldBeConverterToPropertyAnalyzer.Descriptor)
                .WithLocation(sourceFile.FilePath, 5, 5)
                .WithLocation(sourceFile.FilePath, 3, 20)
                .WithArguments("field")
        );

        WithExpectedDiagnostic(
            Diagnostic(FieldCouldBeConverterToPropertyAnalyzer.Descriptor)
                .WithLocation(sourceFile.FilePath, 7, 5)
                .WithLocation(sourceFile.FilePath, 3, 20)
                .WithArguments("field")
        );

        await RunAsync();
    }
}
