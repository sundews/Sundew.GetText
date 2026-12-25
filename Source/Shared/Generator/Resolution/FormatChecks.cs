// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FormatChecks.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

// Linked into the WinUI generator too, where it lands in that generator's namespace and reads its model and descriptor table.
#if SUNDEW_GETTEXT_WINUI_GENERATOR
namespace Sundew.GetText.WinUI.Generator.Resolution;
#else
namespace Sundew.GetText.Xaml.Generator.Resolution;
#endif

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Sundew.GetText.Internal;
using Sundew.GetText.Shared;
#if SUNDEW_GETTEXT_WINUI_GENERATOR
using Sundew.GetText.WinUI.Generator.Model;
#else
using Sundew.GetText.Xaml.Generator.Model;
#endif

/// <summary>
/// Checks that a XAML text can be formatted (SGT3024), and checks the formats written in it (SGT3014, SGT3015). In XAML the msgid is the
/// only place for a format, and the run time applies it as a .NET format string: the first spec of each name to every hole of that name.
/// </summary>
internal static class FormatChecks
{
    /// <summary>
    /// Checks a text.
    /// </summary>
    /// <param name="filePath">The XAML file.</param>
    /// <param name="text">The text usage.</param>
    /// <param name="diagnostics">The diagnostics to add to.</param>
    public static void Check(string filePath, TextUsage text, List<DiagnosticInfo> diagnostics)
    {
        if (text.Layout == NamedLayout.Misplaced)
        {
            var place = NamedHoles.FindMisplaced(text.Names);
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.MisplacedNumber, filePath, text.Usage.Line, text.Usage.Column, text.Where, text.Names[place], place.ToString(CultureInfo.InvariantCulture)));
            return;
        }

        if (text.Layout != NamedLayout.Named && text.Layout != NamedLayout.Numbered)
        {
            return;
        }

        var holes = new List<KeyValuePair<string, string>>();
        if ((text.PluralText != null && !NamedHoles.TryAddHoles(text.PluralText, holes)) || !NamedHoles.TryAddHoles(text.Text, holes))
        {
            return;
        }

        if (text.Layout == NamedLayout.Named)
        {
            // A numbered text is formatted as written, so only a named one loses the other specs.
            foreach (var group in holes.GroupBy(x => x.Key, StringComparer.Ordinal))
            {
                var suffixes = group.Select(x => x.Value).Distinct(StringComparer.Ordinal).ToList();
                if (suffixes.Count > 1)
                {
                    diagnostics.Add(DiagnosticInfo.At(Diagnostics.DifferentFormats, filePath, text.Usage.Line, text.Usage.Column, group.Key, string.Join(", ", suffixes.Select(x => "{" + group.Key + x + "}")), text.Where));
                }
            }
        }

        var reported = new HashSet<string>(StringComparer.Ordinal);
        foreach (var hole in holes)
        {
            var colon = hole.Value.IndexOf(':');
            if (colon < 0)
            {
                continue;
            }

            var format = hole.Value.Substring(colon + 1);
            if (PythonFormat.LooksLikePython(format) && reported.Add(hole.Key + ":" + format))
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.PythonFormat, filePath, text.Usage.Line, text.Usage.Column, hole.Key, format, text.Where));
            }
        }
    }
}
