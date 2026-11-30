using System.Collections;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace Consolo;

abstract class CommandParameter
{
    private CommandParameter() { }
    public abstract Option<string> Name { get; }
    public abstract string SourceName { get; }
    public abstract Option<string> Description { get; }
    public abstract ParameterType Type { get; }
    public string FullyQualifiedTypeName => Type.FullyQualifiedTypeName;
    public abstract string DefaultValue { get; }

    public sealed class Positional(
            string name,
            string sourceName,
            ParameterType type,
            string description,
            ParamsKind @params = ParamsKind.None,
            string paramsTypeName = "") : CommandParameter
    {
        public override Option<string> Name { get; } = name;
        public override ParameterType Type { get; } = type;
        public override Option<string> Description { get; } = description;
        public override string SourceName { get; } = sourceName;
        public ParamsKind Params { get; } = @params;
        // The declared params type, e.g. global::System.Collections.Generic.IEnumerable<string>
        public string ParamsTypeName { get; } = paramsTypeName;
        public bool IsParams => Params != ParamsKind.None;
        public override string DefaultValue { get; } = @params != ParamsKind.None
            ? $"new global::System.Collections.Generic.List<{type.FullyQualifiedTypeName}>()"
            : $"default({type.FullyQualifiedTypeName})";
    }

    public sealed class Option(
            Option<string> name,
            ParameterType type,
            string defaultValue,
            Option<string> helpDefaultValue,
            Option<string> alias,
            string description,
            string sourceName,
            bool isFlag,
            ParamsKind repeated = ParamsKind.None,
            string repeatedTypeName = "") : CommandParameter
    {
        // A repeated option's values are gathered into a List<T>, then passed as its declared collection type
        public ParamsKind Repeated { get; } = repeated;
        // The declared collection type, e.g. string[] or global::System.Collections.Generic.List<int>
        public string RepeatedTypeName { get; } = repeatedTypeName;
        public bool IsRepeated => Repeated != ParamsKind.None;
        public override Option<string> Name { get; } = name;
        public override ParameterType Type { get; } = type;
        public override Option<string> Description { get; } = description;
        public override string SourceName { get; } = sourceName;
        public override string DefaultValue { get; } = defaultValue;
        public Option<string> HelpDefaultValue { get; } = helpDefaultValue;
        public Option<string> Alias { get; } = alias;
        public bool IsFlag { get; } = isFlag;
    }
}
