// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MarkupExtensionSyntax.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Xaml;

using System.Collections.Generic;
using System.Text;

/// <summary>
/// A parsed markup extension: <c>{Type positional, Key=Value, Key='quoted \{ value', Key={Nested ...}}</c>.
/// </summary>
/// <remarks>Values keep nested extensions as text; <see cref="TryParse"/> them again to look inside.</remarks>
internal sealed class MarkupExtensionSyntax
{
    private MarkupExtensionSyntax(string type)
    {
        this.Type = type;
    }

    /// <summary>
    /// Gets the type token as written, such as <c>sgt:Localize</c>.
    /// </summary>
    public string Type { get; }

    /// <summary>
    /// Gets the positional values.
    /// </summary>
    public List<string> Positional { get; } = new List<string>();

    /// <summary>
    /// Gets the named values in order.
    /// </summary>
    public List<KeyValuePair<string, string>> Named { get; } = new List<KeyValuePair<string, string>>();

    /// <summary>
    /// Gets the keys of the named values that were quoted, which are literal even when they start with <c>{</c>.
    /// </summary>
    public HashSet<string> QuotedKeys { get; } = new HashSet<string>(System.StringComparer.Ordinal);

    /// <summary>
    /// Gets a named value.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    public string? Get(string key)
    {
        foreach (var pair in this.Named)
        {
            if (pair.Key == key)
            {
                return pair.Value;
            }
        }

        return null;
    }

    /// <summary>
    /// Gets the type token of a value that starts with <c>{</c>, even when it cannot be parsed.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The type token.</returns>
    public static string GetTypeToken(string value)
    {
        value = value.Trim();
        var end = 1;
        while (end < value.Length && !char.IsWhiteSpace(value[end]) && value[end] != '}' && value[end] != ',')
        {
            end++;
        }

        return end <= 1 ? string.Empty : value.Substring(1, end - 1);
    }

    /// <summary>
    /// Determines whether a value is a markup extension (starts with <c>{</c> and is not escaped with <c>{}</c>).
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> for a markup extension.</returns>
    public static bool IsMarkupExtension(string value)
    {
        value = value.Trim();
        return value.StartsWith("{", System.StringComparison.Ordinal) && !value.StartsWith("{}", System.StringComparison.Ordinal);
    }

    /// <summary>
    /// Parses a markup extension.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="syntax">The syntax.</param>
    /// <param name="error">Why it could not be parsed.</param>
    /// <returns><see langword="true"/> when parsed.</returns>
    public static bool TryParse(string value, out MarkupExtensionSyntax? syntax, out string? error)
    {
        syntax = null;
        error = null;
        value = value.Trim();
        if (value.Length < 2 || value[0] != '{' || value[value.Length - 1] != '}')
        {
            error = "not a markup extension";
            return false;
        }

        var index = 1;
        while (index < value.Length - 1 && !char.IsWhiteSpace(value[index]) && value[index] != '}' && value[index] != ',')
        {
            index++;
        }

        var result = new MarkupExtensionSyntax(value.Substring(1, index - 1));
        if (result.Type.Length == 0)
        {
            error = "no type name";
            return false;
        }

        var end = value.Length - 1;
        while (index < end)
        {
            while (index < end && (char.IsWhiteSpace(value[index]) || value[index] == ','))
            {
                index++;
            }

            if (index >= end)
            {
                break;
            }

            var segmentStart = index;
            string? key = null;
            var keyEnd = index;
            while (keyEnd < end && value[keyEnd] != '=' && value[keyEnd] != ',' && value[keyEnd] != '{' && value[keyEnd] != '\'' && value[keyEnd] != '"')
            {
                keyEnd++;
            }

            if (keyEnd < end && value[keyEnd] == '=')
            {
                key = value.Substring(index, keyEnd - index).Trim();
                index = keyEnd + 1;
                while (index < end && char.IsWhiteSpace(value[index]))
                {
                    index++;
                }
            }

            var builder = new StringBuilder();
            var quoted = index < end && (value[index] == '\'' || value[index] == '"');
            if (quoted)
            {
                if (!TryReadQuoted(value, end, ref index, builder))
                {
                    error = "unterminated quoted value";
                    return false;
                }
            }
            else if (!TryReadUnquoted(value, end, ref index, builder, out error))
            {
                return false;
            }

            var text = quoted ? builder.ToString() : builder.ToString().Trim();
            if (key is null)
            {
                result.Positional.Add(text);
            }
            else
            {
                result.Named.Add(new KeyValuePair<string, string>(key, text));
                if (quoted)
                {
                    result.QuotedKeys.Add(key);
                }
            }

            while (index < end && char.IsWhiteSpace(value[index]))
            {
                index++;
            }

            if (index < end && value[index] != ',')
            {
                error = "unexpected '" + value[index] + "' after the value at " + segmentStart;
                return false;
            }
        }

        syntax = result;
        return true;
    }

    private static bool TryReadQuoted(string value, int end, ref int index, StringBuilder builder)
    {
        var quote = value[index++];
        while (index < end)
        {
            var character = value[index++];
            if (character == '\\' && index < end)
            {
                builder.Append(value[index++]);
                continue;
            }

            if (character == quote)
            {
                return true;
            }

            builder.Append(character);
        }

        return false;
    }

    private static bool TryReadUnquoted(string value, int end, ref int index, StringBuilder builder, out string? error)
    {
        error = null;
        var depth = 0;
        while (index < end)
        {
            var character = value[index];
            if (character == '\\' && index + 1 < end)
            {
                if (depth > 0)
                {
                    // Inside a nested extension the escape is its own: kept, so that {sgt:Plural Text='\{0} file'} in a binding's Source
                    // parses as WinUI does (tester P11).
                    builder.Append(character);
                }

                builder.Append(value[index + 1]);
                index += 2;
                continue;
            }

            if (depth > 0 && (character == '\'' || character == '"') && StartsValue(builder))
            {
                // A quoted value of a nested extension is copied as written, so its braces and commas are not the outer value's.
                builder.Append(character);
                index++;
                while (index < end)
                {
                    var quoted = value[index];
                    if (quoted == '\\' && index + 1 < end)
                    {
                        builder.Append(quoted).Append(value[index + 1]);
                        index += 2;
                        continue;
                    }

                    builder.Append(quoted);
                    index++;
                    if (quoted == character)
                    {
                        break;
                    }
                }

                continue;
            }

            if (character == '{')
            {
                depth++;
            }
            else if (character == '}')
            {
                if (depth == 0)
                {
                    error = "unbalanced '}'";
                    return false;
                }

                depth--;
            }
            else if (character == ',' && depth == 0)
            {
                break;
            }

            builder.Append(character);
            index++;
        }

        if (depth != 0)
        {
            error = "unbalanced '{'";
            return false;
        }

        return true;
    }

    private static bool StartsValue(StringBuilder builder)
    {
        // A quote opens a value only where a value starts: after '=' or ',' (spaces between allowed), as in Text='One, two', or as the first
        // positional value right after the type name ({Type 'value'}). An apostrophe in a word does not (Text=Rock 'n roll, Text=Don't stop).
        var index = builder.Length - 1;
        while (index >= 0 && char.IsWhiteSpace(builder[index]))
        {
            index--;
        }

        if (index < 0)
        {
            return false;
        }

        var last = builder[index];
        if (last == '=' || last == ',')
        {
            return true;
        }

        if (index == builder.Length - 1)
        {
            return false;
        }

        while (index >= 0 && !char.IsWhiteSpace(builder[index]) && builder[index] != '{' && builder[index] != '=' && builder[index] != ',')
        {
            index--;
        }

        return index >= 0 && builder[index] == '{';
    }
}
