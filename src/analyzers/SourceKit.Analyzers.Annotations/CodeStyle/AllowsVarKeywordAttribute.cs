namespace SourceKit.Analyzers.Annotations.CodeStyle;

[AttributeUsage(
    AttributeTargets.Class
    | AttributeTargets.Struct
    | AttributeTargets.Interface
    | AttributeTargets.Enum
    | AttributeTargets.Delegate
    | AttributeTargets.GenericParameter
    | AttributeTargets.ReturnValue,
    Inherited = false)]
#pragma warning disable CS9113 // Parameter is unread.
public sealed class AllowsVarKeywordAttribute(string? justification = null) : Attribute;
#pragma warning restore CS9113 // Parameter is unread.
