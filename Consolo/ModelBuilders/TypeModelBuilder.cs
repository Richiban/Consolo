using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Consolo;

static class TypeModelBuilder
{
    public static ResultWithDiagnostics<TypeModel> GetTypeModel(ITypeSymbol typeSymbol)
    {
        var diagnostics = new List<DiagnosticModel>();
        var underlyingType = typeSymbol.UnwrapNullableValueType();

        return new(
            new TypeModel(
                Name: underlyingType.Name,
                FullyQualifiedName: underlyingType.GetFullyQualifiedName(),
                SpecialType: underlyingType.SpecialType,
                TypeKind: underlyingType.TypeKind,
                HasParseMethod: underlyingType.HasParseMethod(),
                HasCastFromString: underlyingType.HasCastFromString(),
                HasConstructorWithSingleStringParameter: underlyingType.HasConstructorWithSingleStringParameter(),
                AllowedValues: GetEnumValues(underlyingType, diagnostics)
            ), 
            diagnostics);
    }


    private static ImmutableArray<TypeValueModel> GetEnumValues(
        ITypeSymbol typeSymbol, List<DiagnosticModel> diagnostics)
    {
        if (typeSymbol.TypeKind != TypeKind.Enum)
        {
            return ImmutableArray<TypeValueModel>.Empty;
        }

        return typeSymbol
            .GetMembers()
            .Where(member => member.Kind == SymbolKind.Field)
            .Select(GetEnumValue)
            .ToImmutableArray();

        TypeValueModel GetEnumValue(ISymbol member)
        {
            var name = member.Name;
            var xmlComments = XmlCommentModelBuilder.GetXmlComments(member);

            diagnostics.AddRange(xmlComments.Diagnostics);

            return new(name, xmlComments.Result.FlatMap(c => c.Summary));
        }
    }
}