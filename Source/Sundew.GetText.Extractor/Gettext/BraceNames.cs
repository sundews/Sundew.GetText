// --------------------------------------------------------------------------------------------------------------------
// <copyright file="BraceNames.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Gettext;

using System.Collections.Generic;
using System.Text;

/// <summary>
/// The hole names of a brace format (<c>{name}</c>, <c>{name,10:N2}</c>; <c>{{</c> and <c>}}</c> are literal braces), read with the run
/// time's grammar (<c>NamedHoles</c>), and renamed.
/// </summary>
internal static class BraceNames
{
    /// <summary>
    /// Gets the names of a format in order of first appearance.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <returns>The names, or <see langword="null"/> when the format is malformed.</returns>
    public static List<string>? GetNames(string format)
    {
        var names = new List<string>();
        return Sundew.GetText.Internal.NamedHoles.TryAddNames(format, names) ? names : null;
    }

    /// <summary>
    /// Renames the holes of a format; the rest of each hole (<c>,alignment:format</c>) and the text between holes are kept.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <param name="map">The old names and their new names.</param>
    /// <returns>The renamed format, or <see langword="null"/> when the format is malformed.</returns>
    public static string? Rename(string format, IReadOnlyDictionary<string, string> map)
    {
        var builder = new StringBuilder(format.Length);
        var index = 0;
        while (index < format.Length)
        {
            var character = format[index];
            if (character != '{' && character != '}')
            {
                builder.Append(character);
                index++;
                continue;
            }

            if (index + 1 < format.Length && format[index + 1] == character)
            {
                builder.Append(character).Append(character);
                index += 2;
                continue;
            }

            if (character == '}')
            {
                return null;
            }

            var nameStart = index + 1;
            var nameEnd = nameStart;
            while (nameEnd < format.Length && format[nameEnd] is not (',' or ':' or '{' or '}'))
            {
                nameEnd++;
            }

            var end = nameEnd;
            while (end < format.Length && format[end] is not ('{' or '}'))
            {
                end++;
            }

            if (nameEnd == nameStart || end == format.Length || format[end] == '{')
            {
                return null;
            }

            var name = format.Substring(nameStart, nameEnd - nameStart);
            builder.Append('{').Append(map.TryGetValue(name, out var renamed) ? renamed : name).Append(format, nameEnd, end + 1 - nameEnd);
            index = end + 1;
        }

        return builder.ToString();
    }
}
