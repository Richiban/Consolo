using Microsoft.CodeAnalysis;

namespace Consolo;

internal record ParameterModel(
    string Name,
    string SourceName,
    bool IsFlag,
    bool IsRequired,
    Option<string> DefaultValue,
    Option<string> HelpDefaultValue,
    Option<string> Description,
    Option<string> Alias,
    TypeModel Type,
    Option<Location> Location,
    Option<Location> NameLocation,
    Option<Location> AliasLocation,
    ParamsKind Params = ParamsKind.None,
    // The declared collection type of a params parameter or a repeated option
    string ParamsTypeName = "",
    // A collection parameter that isn't params: an option that may be given any number of times
    ParamsKind Repeated = ParamsKind.None);

internal enum ParamsKind
{
    None,
    Array,
    // A C# 13 params collection, e.g. params IEnumerable<T> or params List<T>
    Collection
}
