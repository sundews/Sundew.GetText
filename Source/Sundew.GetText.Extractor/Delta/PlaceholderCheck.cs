// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PlaceholderCheck.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Delta;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Sundew.GetText.Extractor.Po;
using Sundew.GetText.Shared;

/// <summary>
/// The placeholder check of <c>sgx import</c>, as <c>msgfmt -c</c> does it, so an entry that would fail the check is
/// imported fuzzy instead of breaking the next compile:
/// <list type="bullet">
/// <item><c>python-brace-format</c>: a msgstr names only placeholders of the msgid (of msgid_plural for a plural), and holds all of them,
/// except a plural form used for at most four values of n (msgstr[0] of <c>n != 1</c>, probed with msgfmt 1.0);</item>
/// <item><c>csharp-format</c>: the argument count (highest index + 1) equals the msgid's, or is not above it in such a plural form, and no width
/// has spaces around it, unless the msgid has such a width too, because msgfmt then skips the entry;</item>
/// <item>no format flag: a msgstr with a <c>{name}</c> placeholder the msgid does not have (a false friend such as <c>Pause sync</c> →
/// <c>Senest synkroniseret {time}</c>, which msgfmt does not check);</item>
/// <item>a <c>python-brace-format</c> msgstr that msgfmt's grammar rejects without its .NET formats and widths, which it may have
/// (<see cref="Gettext.PythonBraceSyntax"/>);</item>
/// <item>with either flag: a format that looks like Python's, such as <c>.2f</c>, or a width that is not a number (<see cref="TranslationFormats"/>);</item>
/// <item>every entry: a msgstr that does not begin and end with <c>\n</c> as the msgid does.</item>
/// </list>
/// Names are read with the run time's hole grammar (<c>NamedHoles</c>), so <c>{user.Name}</c> and <c>{user.Email}</c> differ, as they do at
/// run time.
/// </summary>
internal static class PlaceholderCheck
{
    private const string PythonBrace = "python-brace";
    private const string CSharp = "csharp";

    /// <summary>
    /// Checks the translations of an entry.
    /// </summary>
    /// <param name="entry">The target entry: its msgid, msgid_plural and flags.</param>
    /// <param name="translations">The translations to check.</param>
    /// <param name="strictForms">For a plural, which forms must hold every placeholder (<see cref="PluralExpression.GetStrictForms"/>).</param>
    /// <returns>The problems; empty when the check passes.</returns>
    public static List<string> Check(PoEntry entry, IReadOnlyList<string> translations, IReadOnlyList<bool> strictForms)
    {
        var problems = new List<string>();
        var language = PoFlags.GetFormatLanguage(entry.Flags);
        var source = entry.IdPlural ?? entry.Id;
        for (var index = 0; index < translations.Count; index++)
        {
            var translation = translations[index];
            if (translation.Length == 0)
            {
                continue;
            }

            var label = entry.IsPlural ? "msgstr[" + index.ToString(CultureInfo.InvariantCulture) + "]" : "msgstr";
            CheckNewlines(entry.Id, translation, label, problems);
            var strict = !entry.IsPlural || index >= strictForms.Count || strictForms[index];
            switch (language)
            {
                case PythonBrace:
                    CheckNames(source, RemoveFormats(translation, label, problems), label, strict, problems);
                    break;
                case CSharp:
                    CheckIndexes(source, RemoveFormats(translation, label, problems), label, strict, problems);
                    CheckWidths(source, translation, label, problems);
                    break;
                case null:
                    CheckUnformatted(entry, translation, label, problems);
                    break;
            }
        }

        return problems;
    }

    private static void CheckNewlines(string id, string translation, string label, List<string> problems)
    {
        // msgfmt -c: "'msgid' and 'msgstr' entries do not both begin (end) with '\n'".
        if (id.StartsWith('\n') != translation.StartsWith('\n'))
        {
            problems.Add(label + (id.StartsWith('\n') ? " does not begin with \\n as the msgid does" : " begins with \\n, the msgid does not"));
        }

        if (id.EndsWith('\n') != translation.EndsWith('\n'))
        {
            problems.Add(label + (id.EndsWith('\n') ? " does not end with \\n as the msgid does" : " ends with \\n, the msgid does not"));
        }
    }

    private static string RemoveFormats(string translation, string label, List<string> problems)
    {
        var found = new List<string>();
        var result = TranslationFormats.Remove(translation, found);
        problems.AddRange(found.Select(x => label + ": " + x));
        return result;
    }

    private static void CheckNames(string source, string translation, string label, bool strict, List<string> problems)
    {
        if (!Gettext.PythonBraceSyntax.IsValid(translation))
        {
            problems.Add(label + " is not a valid Python brace format for msgfmt -c (an unmatched brace or an invalid name)");
            return;
        }

        var expected = Gettext.BraceNames.GetNames(source) ?? new List<string>();
        var actual = Gettext.BraceNames.GetNames(translation);
        if (actual is null)
        {
            problems.Add(label + " is not a valid brace format (unmatched { or })");
            return;
        }

        foreach (var name in actual.Where(x => !expected.Contains(x, StringComparer.Ordinal)))
        {
            problems.Add(label + " has {" + name + "}, which the msgid does not have");
        }

        if (strict)
        {
            foreach (var name in expected.Where(x => !actual.Contains(x, StringComparer.Ordinal)))
            {
                problems.Add(label + " lacks {" + name + "}");
            }
        }
    }

    private static void CheckIndexes(string source, string translation, string label, bool strict, List<string> problems)
    {
        var expected = GetArgumentCount(source) ?? 0;
        var actual = GetArgumentCount(translation);
        if (actual is null)
        {
            problems.Add(label + " is not a valid C# format (an unmatched brace or a hole that is not a number)");
            return;
        }

        if (actual > expected || (strict && actual != expected))
        {
            problems.Add(label + " uses " + actual.Value.ToString(CultureInfo.InvariantCulture) + " arguments, the msgid " + expected.ToString(CultureInfo.InvariantCulture));
        }
    }

    private static void CheckWidths(string source, string translation, string label, List<string> problems)
    {
        if (GetSpacedWidths(source).Count > 0)
        {
            return;
        }

        foreach (var placeholder in GetSpacedWidths(translation))
        {
            problems.Add(label + " has spaces around the width of {" + placeholder + "}, which msgfmt -c does not allow");
        }
    }

    /// <summary>
    /// Gets the placeholders with a space beside their width, as in <c>{0, 5}</c>, which .NET allows.
    /// </summary>
    private static List<string> GetSpacedWidths(string format)
    {
        var holes = new List<KeyValuePair<string, string>>();
        _ = Sundew.GetText.Internal.NamedHoles.TryAddHoles(format, holes);
        return holes.Where(x => x.Value.StartsWith(',') && x.Value.Split(':')[0].Contains(' ', StringComparison.Ordinal)).Select(x => x.Key).Distinct(StringComparer.Ordinal).ToList();
    }

    private static void CheckUnformatted(PoEntry entry, string translation, string label, List<string> problems)
    {
        var actual = Gettext.BraceNames.GetNames(translation);
        if (actual is null || actual.Count == 0)
        {
            return;
        }

        var expected = new List<string>();
        _ = Sundew.GetText.Internal.NamedHoles.TryAddNames(entry.Id, expected);
        if (entry.IdPlural != null)
        {
            _ = Sundew.GetText.Internal.NamedHoles.TryAddNames(entry.IdPlural, expected);
        }

        foreach (var name in actual.Where(x => !expected.Contains(x, StringComparer.Ordinal)))
        {
            problems.Add(label + " has {" + name + "}, but the msgid has no such placeholder");
        }
    }

    private static int? GetArgumentCount(string format)
    {
        var holes = new List<KeyValuePair<string, string>>();
        if (!Sundew.GetText.Internal.NamedHoles.TryAddHoles(format, holes))
        {
            return null;
        }

        var count = 0;
        foreach (var hole in holes)
        {
            if (!int.TryParse(hole.Key, NumberStyles.None, CultureInfo.InvariantCulture, out var index))
            {
                return null;
            }

            count = Math.Max(count, index + 1);
        }

        return count;
    }
}
