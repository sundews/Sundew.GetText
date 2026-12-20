// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PoFlags.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Po;

using System;
using System.Collections.Generic;

/// <summary>
/// The flags of an entry as GNU gettext 1.0 writes them: <c>fuzzy</c> first, then the format flags in gettext's order, then <c>range:</c>,
/// then <c>no-wrap</c>; unknown flags, <c>wrap</c> and <c>sticky</c> dropped, and <c>possible-X-format</c> written <c>X-format</c>.
/// </summary>
internal static class PoFlags
{
    /// <summary>The format flag of named and numbered placeholders without .NET specs.</summary>
    public const string PythonBraceFormat = "python-brace-format";

    /// <summary>The format flag of numbered placeholders with .NET alignments or formats.</summary>
    public const string CSharpFormat = "csharp-format";

    /// <summary>The flag that turns off wrapping.</summary>
    public const string NoWrap = "no-wrap";

    /// <summary>
    /// The format languages of gettext 1.0, in the order its writer puts their flags.
    /// </summary>
    public static readonly IReadOnlyList<string> FormatLanguages = new[]
    {
        "c", "objc", "c++", "python", "python-brace", "java", "java-printf", "csharp", "javascript", "scheme", "lisp", "elisp", "librep", "rust",
        "go", "ruby", "sh", "sh-printf", "awk", "lua", "object-pascal", "modula2", "d", "ocaml", "smalltalk", "qt", "qt-plural", "kde", "kde-kuit",
        "boost", "tcl", "perl", "perl-brace", "php", "gcc-internal", "gfc-internal", "ycp",
    };

    private const string FormatSuffix = "-format";
    private const string RangePrefix = "range:";

    /// <summary>
    /// Normalizes flags as gettext writes them.
    /// </summary>
    /// <param name="flags">The flags as read or set.</param>
    /// <param name="hasTranslation">Whether the entry's first msgstr is filled; gettext drops <c>fuzzy</c> otherwise.</param>
    /// <returns>The flags to write.</returns>
    public static List<string> Normalize(IEnumerable<string> flags, bool hasTranslation)
    {
        var fuzzy = false;
        var noWrap = false;
        string? range = null;
        var formats = new string?[FormatLanguages.Count];
        foreach (var flag in flags)
        {
            if (flag == PoEntry.FuzzyFlag)
            {
                fuzzy = true;
                continue;
            }

            if (flag == NoWrap)
            {
                noWrap = true;
                continue;
            }

            if (flag.StartsWith(RangePrefix, StringComparison.Ordinal))
            {
                range = NormalizeRange(flag) ?? range;
                continue;
            }

            if (!flag.EndsWith(FormatSuffix, StringComparison.Ordinal))
            {
                continue;
            }

            var language = flag.Substring(0, flag.Length - FormatSuffix.Length);
            var state = flag;
            if (language.StartsWith("no-", StringComparison.Ordinal))
            {
                language = language.Substring(3);
            }
            else if (language.StartsWith("possible-", StringComparison.Ordinal))
            {
                language = language.Substring(9);
                state = language + FormatSuffix;
            }

            var index = IndexOf(language);
            if (index >= 0)
            {
                formats[index] = state;
            }
        }

        var result = new List<string>();
        if (fuzzy && hasTranslation)
        {
            result.Add(PoEntry.FuzzyFlag);
        }

        foreach (var format in formats)
        {
            if (format != null)
            {
                result.Add(format);
            }
        }

        if (range != null)
        {
            result.Add(range);
        }

        if (noWrap)
        {
            result.Add(NoWrap);
        }

        return result;
    }

    /// <summary>
    /// Gets the format of an entry's directives for wrapping: <c>python-brace</c>, <c>csharp</c> or another language with a format flag.
    /// </summary>
    /// <param name="flags">The flags.</param>
    /// <returns>The language, or <see langword="null"/> when the entry has no format flag.</returns>
    public static string? GetFormatLanguage(IEnumerable<string> flags)
    {
        foreach (var flag in flags)
        {
            if (flag.EndsWith(FormatSuffix, StringComparison.Ordinal) && !flag.StartsWith("no-", StringComparison.Ordinal))
            {
                var language = flag.Substring(0, flag.Length - FormatSuffix.Length);
                return language.StartsWith("possible-", StringComparison.Ordinal) ? language.Substring(9) : language;
            }
        }

        return null;
    }

    private static int IndexOf(string language)
    {
        for (var index = 0; index < FormatLanguages.Count; index++)
        {
            if (FormatLanguages[index] == language)
            {
                return index;
            }
        }

        return -1;
    }

    private static string? NormalizeRange(string flag)
    {
        var text = flag.Substring(RangePrefix.Length).Trim();
        var dots = text.IndexOf("..", StringComparison.Ordinal);
        if (dots <= 0 || !int.TryParse(text.Substring(0, dots).Trim(), out var min) || !int.TryParse(text.Substring(dots + 2).Trim(), out var max) || min < 0 || max < min)
        {
            return null;
        }

        return RangePrefix + " " + min + ".." + max;
    }
}
