// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CultureNames.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// Computes the culture names a lookup tries for a culture, most specific first.
/// </summary>
internal static class CultureNames
{
    private const int MaximumParents = 16;

    /// <summary>
    /// Gets the fallback chain of a culture: its name, the names of its parents up to the invariant culture, and then every
    /// truncation of its name at a '-' that is not in the list yet.
    /// </summary>
    /// <remarks>
    /// fr-CA gives fr-CA, fr; zh-TW gives zh-TW, zh-Hant, zh. The truncations make the chain work under InvariantGlobalization,
    /// where every culture's parent is the invariant culture. The invariant culture has no names.
    /// </remarks>
    /// <param name="culture">The culture.</param>
    /// <returns>The names to try, in order.</returns>
    public static string[] For(CultureInfo culture)
    {
        var names = new List<string>(4);
        var current = culture;
        for (var i = 0; i < MaximumParents && current != null && current.Name.Length != 0; i++)
        {
            Add(names, current.Name);
            current = current.Parent;
        }

        var name = culture.Name;
        for (var index = name.LastIndexOf('-'); index > 0; index = name.LastIndexOf('-'))
        {
            name = name.Substring(0, index);
            Add(names, name);
        }

        return names.ToArray();
    }

    private static void Add(List<string> names, string name)
    {
        foreach (var existing in names)
        {
            if (string.Equals(existing, name, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }

        names.Add(name);
    }
}
