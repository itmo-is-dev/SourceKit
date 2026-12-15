namespace SourceKit.Analyzers.Annotations.CodeStyle;

[AttributeUsage(
    AttributeTargets.Class
    | AttributeTargets.Struct
    | AttributeTargets.Interface
    | AttributeTargets.Enum
    | AttributeTargets.Delegate
    | AttributeTargets.GenericParameter,
    Inherited = false)]
public sealed class AllowsVarKeywordAttribute : Attribute;
