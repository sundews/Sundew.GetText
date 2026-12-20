// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PoHeader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Po;

using System;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// The fields of a header msgstr (<c>Name: value\n</c> lines): read and set in place, unknown fields and their order kept.
/// </summary>
internal readonly struct PoHeader
{
    private readonly PoFile file;

    /// <summary>
    /// Initializes a new instance of the <see cref="PoHeader"/> struct.
    /// </summary>
    /// <param name="file">The file.</param>
    public PoHeader(PoFile file)
    {
        this.file = file;
    }

    /// <summary>
    /// Splits a header msgstr into its fields.
    /// </summary>
    /// <param name="text">The header msgstr.</param>
    /// <returns>The fields in order; a line without a colon has an empty value.</returns>
    public static List<KeyValuePair<string, string>> Parse(string text)
    {
        var fields = new List<KeyValuePair<string, string>>();
        foreach (var line in text.Split('\n'))
        {
            if (line.Length == 0)
            {
                continue;
            }

            var colon = line.IndexOf(':', StringComparison.Ordinal);
            fields.Add(colon < 0
                ? new KeyValuePair<string, string>(line, string.Empty)
                : new KeyValuePair<string, string>(line.Substring(0, colon), line.Substring(colon + 1).TrimStart(' ')));
        }

        return fields;
    }

    /// <summary>
    /// Joins fields into a header msgstr: one <c>Name: value\n</c> line each.
    /// </summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The header msgstr.</returns>
    public static string Format(IEnumerable<KeyValuePair<string, string>> fields)
    {
        var builder = new StringBuilder();
        foreach (var field in fields)
        {
            builder.Append(field.Key).Append(": ").Append(field.Value).Append('\n');
        }

        return builder.ToString();
    }

    /// <summary>
    /// Gets the value of a field.
    /// </summary>
    /// <param name="name">The field name, compared case-insensitively as gettext does.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    public string? Get(string name)
    {
        var header = this.file.Header;
        if (header is null || header.Translations.Count == 0)
        {
            return null;
        }

        foreach (var field in Parse(header.Translations[0]))
        {
            if (string.Equals(field.Key, name, StringComparison.OrdinalIgnoreCase))
            {
                return field.Value;
            }
        }

        return null;
    }

    /// <summary>
    /// Sets the value of a field, in place when it exists, else at the end. Only that line is written: the other lines of the header stay
    /// exactly as they are (a hand-edited <c>Key:value</c> is not reformatted).
    /// </summary>
    /// <param name="name">The field name.</param>
    /// <param name="value">The value.</param>
    public void Set(string name, string value)
    {
        var header = this.file.Header;
        if (header is null)
        {
            header = new PoEntry(null, string.Empty, null);
            this.file.Header = header;
        }

        if (header.Translations.Count == 0)
        {
            header.Translations.Add(string.Empty);
        }

        var text = header.Translations[0];
        var lines = text.Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            var colon = lines[index].IndexOf(':', StringComparison.Ordinal);
            if (colon >= 0 && string.Equals(lines[index].Substring(0, colon), name, StringComparison.OrdinalIgnoreCase))
            {
                lines[index] = lines[index].Substring(0, colon) + ": " + value;
                header.Translations[0] = string.Join('\n', lines);
                return;
            }
        }

        header.Translations[0] = text + (text.Length == 0 || text.EndsWith('\n') ? string.Empty : "\n") + name + ": " + value + "\n";
    }
}
