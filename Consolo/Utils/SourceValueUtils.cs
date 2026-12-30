using System;
using System.Globalization;
using System.Text;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;

namespace Consolo;

public static class SourceValueUtils
{
    public static string SourceValue(object? value, ITypeSymbol typeSymbol)
    {
        var isNullableValueType = typeSymbol.IsNullableValueType();
        var underlyingType = typeSymbol.UnwrapNullableValueType();
        var declaredTypeName = isNullableValueType
            ? $"{underlyingType.GetFullyQualifiedName()}?"
            : typeSymbol.GetFullyQualifiedName();

        if (value is null)
        {
            return $"default({declaredTypeName})";
        }

        if (underlyingType.TypeKind == TypeKind.Enum)
        {
            var rawValue = Convert.ToString(value, CultureInfo.InvariantCulture);
            return $"({declaredTypeName}){rawValue}";
        }

        var literal = value switch
        {
            string s => $"\"{EscapeCSharpString(s)}\"",
            bool b => b ? "true" : "false",
            char c => c == '\'' ? "'\\''" : $"'{EscapeCSharpString(c.ToString())}'",
            float f => $"{f.ToString("R", CultureInfo.InvariantCulture)}f",
            double d => $"{d.ToString("R", CultureInfo.InvariantCulture)}d",
            decimal m => $"{m.ToString(CultureInfo.InvariantCulture)}m",
            long l => $"{l.ToString(CultureInfo.InvariantCulture)}L",
            ulong ul => $"{ul.ToString(CultureInfo.InvariantCulture)}UL",
            uint ui => $"{ui.ToString(CultureInfo.InvariantCulture)}U",
            short or ushort or byte or sbyte =>
                $"({underlyingType.GetFullyQualifiedName()}){Convert.ToString(value, CultureInfo.InvariantCulture)}",
            int i => i.ToString(CultureInfo.InvariantCulture),
            _ => throw new InvalidOperationException($"Unsupported parameter symbol: {declaredTypeName}"),
        };

        return isNullableValueType
            ? $"({declaredTypeName}){literal}"
            : literal;
    }

    internal static string EscapeCSharpString(string str)
    {
        var sb = new StringBuilder();

        foreach (char c in str)
        {
            switch (c)
            {
                case '\\':
                    sb.Append("\\\\");

                    break;

                case '"':
                    sb.Append("\\\"");

                    break;

                case '\n':
                    sb.Append("\\n");

                    break;

                case '\r':
                    sb.Append("\\r");

                    break;

                case '\t':
                    sb.Append("\\t");

                    break;

                default:
                    // For other non-printable characters, use a unicode escape sequence
                    if (char.IsControl(c))
                    {
                        sb.AppendFormat("\\u{0:X4}", (int)c);
                    }
                    else
                    {
                        sb.Append(c);
                    }

                    break;
            }
        }

        return sb.ToString();
    }
}