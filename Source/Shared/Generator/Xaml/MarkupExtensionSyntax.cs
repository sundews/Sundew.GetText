// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MarkupExtensionSyntax.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Xaml;

using System;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// A parsed markup extension: <c>{Type positional, 'quoted \{ value', Key=Value, Key={Nested ...}}</c>, as WPF and Avalonia read it.
/// </summary>
/// <remarks>Nested extensions are kept as text; <see cref="TryParse"/> them again to look inside.</remarks>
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
    public List<MarkupValue> Positional { get; } = new List<MarkupValue>();

    /// <summary>
    /// Gets the named values in order.
    /// </summary>
    public List<KeyValuePair<string, MarkupValue>> Named { get; } = new List<KeyValuePair<string, MarkupValue>>();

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
        return value.StartsWith("{", StringComparison.Ordinal) && !value.StartsWith("{}", StringComparison.Ordinal);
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

            MarkupValue item;
            if (index < end && (value[index] == '\'' || value[index] == '"'))
            {
                var builder = new StringBuilder();
                if (!TryReadQuoted(value, end, ref index, builder, out var startsWithBrace))
                {
                    error = "unterminated quoted value";
                    return false;
                }

                // WPF reads a quoted value that starts with an unescaped '{' as a markup extension too: '{0} files' fails at load,
                // while '{}{0} files' and '\{0} files' are texts.
                var quoted = builder.ToString();
                item = startsWithBrace && !quoted.StartsWith("{}", StringComparison.Ordinal) ? MarkupValue.Extension(quoted) : MarkupValue.Literal(quoted);
            }
            else
            {
                var builder = new StringBuilder();
                if (!TryReadUnquoted(value, end, ref index, builder, out var isExtension, out error))
                {
                    return false;
                }

                var text = builder.ToString().Trim();
                item = isExtension && !text.StartsWith("{}", StringComparison.Ordinal) ? MarkupValue.Extension(text) : MarkupValue.Literal(text);
            }

            if (key is null)
            {
                if (result.Named.Count != 0)
                {
                    error = "a positional value after a named one";
                    return false;
                }

                result.Positional.Add(item);
            }
            else
            {
                if (key.Length == 0)
                {
                    error = "a value without a name before '='";
                    return false;
                }

                result.Named.Add(new KeyValuePair<string, MarkupValue>(key, item));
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

    /// <summary>
    /// Gets a named value.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    public MarkupValue? Get(string key)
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

    private static bool TryReadQuoted(string value, int end, ref int index, StringBuilder builder, out bool startsWithBrace)
    {
        var quote = value[index++];
        startsWithBrace = index < end && value[index] == '{';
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

    private static bool TryReadUnquoted(string value, int end, ref int index, StringBuilder builder, out bool isExtension, out string? error)
    {
        error = null;
        isExtension = false;
        var depth = 0;
        var first = true;
        while (index < end)
        {
            var character = value[index];
            if (character == '\\' && index + 1 < end)
            {
                if (depth > 0)
                {
                    // Inside a nested extension the escape is its own: kept for the nested extension's parse, so that
                    // {Binding Source={sgt:Plural Text=\{0\} file}} reads '{0} file' as WPF and Avalonia do, not a markup extension.
                    builder.Append(character);
                }

                builder.Append(value[index + 1]);
                index += 2;
                first = false;
                continue;
            }

            if (depth > 0 && (character == '\'' || character == '"') && StartsValue(builder))
            {
                // A quoted value of a nested extension is copied as written, so its braces, commas and escapes are not the outer value's
                // (Avalonia reads {Binding Source={sgt:Plural Text='\{0} file, or {1}'}}; WPF's markup compiler rejects it with MC3043).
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
                if (first)
                {
                    isExtension = true;
                }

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

            if (!char.IsWhiteSpace(character))
            {
                first = false;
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
        // A quote opens a value only where a value starts: after '=' or ',' (spaces between allowed), or as the first positional value
        // right after the type name ({Type 'value'}). An apostrophe in a word does not (Text=Rock 'n roll, Text=Don't stop).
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
