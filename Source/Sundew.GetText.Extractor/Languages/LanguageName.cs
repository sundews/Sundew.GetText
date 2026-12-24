// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LanguageName.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Languages;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

/// <summary>
/// The name of a language as .NET spells it, which is how the run time looks for its catalogs, and as gettext spells it, for the
/// <c>Language</c> header.
/// </summary>
/// <param name="Name">The .NET culture name, such as <c>pt-BR</c> or <c>sr-Latn</c>.</param>
internal sealed record LanguageName(string Name)
{
    private const string LatinScript = "Latn";
    private static readonly Regex WellFormed = new Regex("^[A-Za-z]{2,3}([-_][A-Za-z0-9]{2,8})*$", RegexOptions.CultureInvariant);

    // language[-Script][-REGION][-variant], as BCP 47 has them.
    private static readonly Regex HasCultureParts = new Regex("^[a-z]{2,3}(-[A-Za-z]{4})?(-([A-Z]{2}|[0-9]{3}))?(-([A-Za-z0-9]{5,8}|[0-9][A-Za-z0-9]{3}))*$", RegexOptions.CultureInvariant);

    // Names that .NET does not use, or only passes through, so a catalog with that name is not found: replaced language codes, countries
    // written for the language, and the old .NET names of the Chinese scripts, which no culture has as its parent.
    private static readonly Dictionary<string, string> Replacements = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["in"] = "id",
        ["iw"] = "he",
        ["ji"] = "yi",
        ["jw"] = "jv",
        ["mo"] = "ro",
        ["sh"] = "sr-Latn",
        ["tl"] = "fil",
        ["cn"] = "zh-CN",
        ["cz"] = "cs",
        ["dk"] = "da",
        ["gr"] = "el",
        ["jp"] = "ja",
        ["ua"] = "uk",
        ["vn"] = "vi",
        ["zh-CHS"] = "zh-Hans",
        ["zh-CHT"] = "zh-Hant",
    };

    // gettext names a script as a modifier, where .NET has a script code.
    private static readonly Dictionary<string, string> ScriptModifiers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [LatinScript] = "latin",
        ["Cyrl"] = "cyrillic",
        ["Arab"] = "arabic",
        ["Deva"] = "devanagari",
    };

    // The scripts that gettext takes for granted, so its name has no modifier.
    private static readonly HashSet<string> UsualScripts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "az-Latn", "bs-Latn", "ff-Latn", "ks-Arab", "pa-Guru", "sd-Arab", "sr-Cyrl", "su-Latn", "uz-Latn",
    };

    /// <summary>
    /// Gets the name as gettext writes it in the <c>Language</c> header: <c>pt_BR</c>, <c>sr@latin</c> for <c>sr-Latn</c>, and
    /// <c>zh_CN</c> and <c>zh_TW</c> for <c>zh-Hans</c> and <c>zh-Hant</c>.
    /// </summary>
    public string GettextName => GetGettextName(this.Name);

    /// <summary>
    /// Gets the language without script and region, such as <c>pt</c> of <c>pt-BR</c>.
    /// </summary>
    public string Language => this.Name.Split('-')[0];

    /// <summary>
    /// Reads the name of a language: a .NET culture name, also with <c>_</c> instead of <c>-</c> and in any case.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The name.</returns>
    /// <exception cref="SgxInputException">The language is not known; the message suggests the .NET name when there is one.</exception>
    public static LanguageName Parse(string text)
    {
        return Parse(text, HasCultureData());
    }

    /// <summary>
    /// Reads the name of a language, with or without the culture data of .NET.
    /// </summary>
    /// <remarks>
    /// .NET with ICU creates a culture for almost every well-formed name, so a created culture says nothing. A name is known when .NET has
    /// data for it (<c>GetCultureInfo(name, predefinedOnly: true)</c>), or when it is a language, without script or region, that sgx has a
    /// plural rule for. Without culture data (InvariantGlobalization, as in many container images), sgx knows a name by its language, and
    /// the rest only has to look like a script, a region and a variant.
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="hasCultureData">Whether .NET has culture data.</param>
    /// <returns>The name.</returns>
    /// <exception cref="SgxInputException">The language is not known; the message suggests the .NET name when there is one.</exception>
    public static LanguageName Parse(string text, bool hasCultureData)
    {
        var name = Find(text, hasCultureData);
        if (name != null)
        {
            return new LanguageName(name);
        }

        var suggestion = Suggest(text, hasCultureData);
        throw new SgxInputException("'" + text + "' is not a language .NET knows" + (suggestion is null ? "; write its .NET name, such as da, pt-BR or sr-Latn." : ". Did you mean " + suggestion + "?"));
    }

    /// <summary>
    /// Gets the name as gettext writes it, from a .NET culture name.
    /// </summary>
    /// <param name="name">The .NET culture name.</param>
    /// <returns>The gettext name.</returns>
    public static string GetGettextName(string name)
    {
        var parts = name.Replace('_', '-').Split('-');
        var language = parts[0];
        var region = parts.Skip(1).FirstOrDefault(IsRegion);
        var modifier = parts.Skip(1).FirstOrDefault(x => x.Length > 4);
        var script = parts.Skip(1).FirstOrDefault(IsScript);
        if (script != null && string.Equals(language, "zh", StringComparison.OrdinalIgnoreCase))
        {
            // gettext tells the Chinese scripts apart by region.
            region ??= string.Equals(script, "Hant", StringComparison.OrdinalIgnoreCase) ? "TW" : "CN";
        }
        else if (script != null && !UsualScripts.Contains(language + "-" + script))
        {
            modifier ??= ScriptModifiers.TryGetValue(script, out var scriptModifier) ? scriptModifier : script;
        }

        return language + (region is null ? string.Empty : "_" + region) + (modifier is null ? string.Empty : "@" + modifier.ToLowerInvariant());
    }

    private static bool HasCultureData()
    {
        return FindCulture("en") != null;
    }

    private static string? Find(string text, bool hasCultureData)
    {
        if (!WellFormed.IsMatch(text))
        {
            return null;
        }

        var parts = text.Split('-', '_');
        var name = Normalize(parts);
        if (Replacements.ContainsKey(parts[0]) || Replacements.ContainsKey(name))
        {
            return null;
        }

        var culture = hasCultureData ? FindCulture(name) : null;
        return culture ?? (PluralFormsTable.HasLanguage(parts[0]) && (parts.Length == 1 || (!hasCultureData && HasCultureParts.IsMatch(name))) ? name : null);
    }

    private static string? FindCulture(string name)
    {
        // Predefined first: otherwise ICU makes a culture of any well-formed name, typos included. Such a made-up culture is a user custom
        // one; some that .NET knows by their identifier (ca-ES-valencia on Windows) are not, although ICU has no data of their own.
        foreach (var predefinedOnly in new[] { true, false })
        {
            try
            {
                var culture = CultureInfo.GetCultureInfo(name, predefinedOnly);
                if (culture.Name.Length > 0 && (predefinedOnly || (culture.CultureTypes & CultureTypes.UserCustomCulture) == 0))
                {
                    return culture.Name;
                }
            }
            catch (CultureNotFoundException)
            {
                // Not known this way.
            }
        }

        return null;
    }

    private static string? Suggest(string text, bool hasCultureData)
    {
        // language[_REGION][.CODESET][@modifier], as gettext and POSIX locales are named.
        var nameLength = text.IndexOfAny(new[] { '.', '@' });
        var modifierStart = text.IndexOf('@', StringComparison.Ordinal);
        var parts = (nameLength < 0 ? text : text.Substring(0, nameLength)).Split('-', '_');
        var modifier = modifierStart < 0 ? null : text.Substring(modifierStart + 1);
        var script = ScriptModifiers.FirstOrDefault(x => string.Equals(x.Value, modifier, StringComparison.OrdinalIgnoreCase)).Key;
        var language = Replacements.TryGetValue(parts[0], out var replacement) ? replacement : parts[0];
        var rest = parts.Skip(1).ToList();
        var candidates = new List<string>();
        if (Replacements.TryGetValue(string.Join('-', parts), out var wholeReplacement))
        {
            candidates.Add(wholeReplacement);
        }

        if (script != null)
        {
            candidates.Add(string.Join('-', rest.Prepend(script).Prepend(language)));
            candidates.Add(language + "-" + script);
        }

        if (string.Equals(modifier, "valencia", StringComparison.OrdinalIgnoreCase))
        {
            candidates.Add(language + "-ES-valencia");
        }

        candidates.Add(string.Join('-', rest.Prepend(language)));
        candidates.Add(language);
        var suggestion = candidates.Select(x => Find(x, hasCultureData)).FirstOrDefault(x => x != null);

        // Danish: the English name of a language.
        return suggestion ?? CultureInfo.GetCultures(CultureTypes.NeutralCultures).FirstOrDefault(x => string.Equals(x.EnglishName, text, StringComparison.OrdinalIgnoreCase))?.Name;
    }

    private static string Normalize(string[] parts)
    {
        // The case of BCP 47: language, Script, REGION, variant. .NET does it too, but not without culture data.
        return string.Join('-', parts.Select((x, index) => index == 0
            ? x.ToLowerInvariant()
            : IsScript(x)
                ? char.ToUpperInvariant(x[0]) + x.Substring(1).ToLowerInvariant()
                : IsRegion(x) ? x.ToUpperInvariant() : x));
    }

    private static bool IsScript(string part)
    {
        return part.Length == 4 && char.IsAsciiLetter(part[0]);
    }

    private static bool IsRegion(string part)
    {
        return part.Length == 2 || (part.Length == 3 && char.IsAsciiDigit(part[0]));
    }
}
