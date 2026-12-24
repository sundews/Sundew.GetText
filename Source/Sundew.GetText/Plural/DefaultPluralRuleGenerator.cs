// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DefaultPluralRuleGenerator.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural;

using System;
#if DEBUG
using System.Diagnostics;
#endif
using System.Globalization;
using Sundew.GetText.Plural.Formulas;

/// <summary>
/// Default plural rule generator: a plural rule per language, for catalogs without a Plural-Forms header.
/// </summary>
/// <remarks>
/// Every rule evaluates the count as unsigned, as gettext does.
/// </remarks>
public class DefaultPluralRuleGenerator : IPluralRuleGenerator
{
    private static readonly char[] NameSeparators = { '-', '_' };

    /// <summary>
    /// Creates a plural rule for given culture.
    /// </summary>
    /// <remarks>
    /// <para>Most rules are the formulas that catalogs of the language commonly have in their Plural-Forms header; the others were created using
    /// information from http://cldr.unicode.org/.</para>
    /// <para>The language is the culture's <see cref="CultureInfo.TwoLetterISOLanguageName"/>, or the first part of its name when that is
    /// "iv" or empty, as for a culture created under InvariantGlobalization. The country matters only for Portuguese: pt-BR has a rule of its own.</para>
    /// </remarks>
    /// <param name="cultureInfo">The culture to create the plural rule for.</param>
    /// <returns>The plural rule.</returns>
    public virtual IPluralRule CreateRule(CultureInfo cultureInfo)
    {
        if (cultureInfo == null)
        {
            throw new ArgumentNullException(nameof(cultureInfo));
        }

        string langCode = GetLanguage(cultureInfo);
#if DEBUG
        Trace.WriteLine($"Creating a built-in plural rule for langcode \"{langCode}\" for locale \"{cultureInfo.Name}\".", "GetText");
#endif

        // Brazil counts as French does (0 is singular), unlike the other countries that speak Portuguese.
        if (langCode == "pt" && IsBrazilian(cultureInfo.Name))
        {
            return new PluralRule(2, KnownPluralFormulas.French);
        }

        switch (langCode)
        {
            case "bm":
            case "bo":
            case "dz":
            case "id":
            case "ig":
            case "ii":
            case "ja":
            case "jv":
            case "kde":
            case "kea":
            case "km":
            case "ko":
            case "lo":
            case "ms":
            case "my":
            case "sah":
            case "ses":
            case "sg":
            case "th":
            case "to":
            case "vi":
            case "wo":
            case "yo":
            case "zh":
                return new PluralRule(1, KnownPluralFormulas.OneForm);

            case "ar":
                return new PluralRule(6, KnownPluralFormulas.Arabic);

            case "asa":
            case "af":
            case "az":
            case "bem":
            case "bez":
            case "bg":
            case "bn":
            case "brx":
            case "ca":
            case "cgg":
            case "chr":
            case "da":
            case "de":
            case "dv":
            case "ee":
            case "el":
            case "en":
            case "eo":
            case "es":
            case "et":
            case "eu":
            case "fi":
            case "fo":
            case "fur":
            case "fy":
            case "gl":
            case "gsw":
            case "gu":
            case "ha":
            case "haw":
            case "he":
            case "hu":
            case "it":
            case "jmc":
            case "ka":
            case "kaj":
            case "kcg":
            case "kk":
            case "kl":
            case "ksb":
            case "ku":
            case "lb":
            case "lg":
            case "mas":
            case "ml":
            case "mn":
            case "mr":
            case "nah":
            case "nb":
            case "nd":
            case "ne":
            case "nl":
            case "nn":
            case "no":
            case "nr":
            case "ny":
            case "nyn":
            case "om":
            case "or":
            case "pa":
            case "pap":
            case "ps":
            case "pt":
            case "rof":
            case "rm":
            case "rwk":
            case "saq":
            case "seh":
            case "sn":
            case "so":
            case "sq":
            case "ss":
            case "ssy":
            case "st":
            case "sv":
            case "sw":
            case "syr":
            case "ta":
            case "te":
            case "teo":
            case "tig":
            case "tk":
            case "tn":
            case "tr":
            case "ts":
            case "ur":
            case "wae":
            case "ve":
            case "vun":
            case "xh":
            case "xog":
            case "zu":
                return new PluralRule(2, KnownPluralFormulas.NotOne);

            case "ak":
            case "am":
            case "bh":
            case "fa":
            case "fil":
            case "ff":
            case "fr":
            case "guw":
            case "hi":
            case "kab":
            case "kn":
            case "ln":
            case "mg":
            case "nso":
            case "ti":
            case "wa":
                return new PluralRule(2, KnownPluralFormulas.French);

            case "lv":
                return new PluralRule(3, KnownPluralFormulas.Latvian);

            case "is":
                return new PluralRule(2, KnownPluralFormulas.Icelandic);

            case "ga":
            case "iu":
            case "kw":
            case "naq":
            case "se":
            case "sma":
            case "smi":
            case "smj":
            case "smn":
            case "sms":
                return new PluralRule(3, OneTwoOther);

            case "ro":
            case "mo":
                return new PluralRule(3, KnownPluralFormulas.Romanian);

            case "lt":
                return new PluralRule(3, KnownPluralFormulas.Lithuanian);

            case "be":
            case "bs":
            case "hr":
            case "ru":
            case "sh":
            case "sr":
            case "uk":
                return new PluralRule(3, KnownPluralFormulas.Russian);

            case "cs":
            case "sk":
                return new PluralRule(3, KnownPluralFormulas.Czech);

            case "pl":
                return new PluralRule(3, KnownPluralFormulas.PolishOld);

            case "sl":
                return new PluralRule(4, KnownPluralFormulas.Slovenian);

            case "mt":
                return new PluralRule(4, KnownPluralFormulas.Maltese);

            case "mk":
                return new PluralRule(2, Macedonian);

            case "cy":
                return new PluralRule(4, KnownPluralFormulas.Welsh);

            case "lag":
            case "ksh":
                return new PluralRule(3, ZeroOneOther);

            case "shi":
                return new PluralRule(3, Tachelhit);

            case "tzm":
                return new PluralRule(2, CentralAtlasTamazight);

            case "gv":
                return new PluralRule(2, Manx);

            case "gd":
                return new PluralRule(4, KnownPluralFormulas.ScottishGaelic);
        }

        return PluralRule.Default;
    }

    private static string GetLanguage(CultureInfo cultureInfo)
    {
        string language = cultureInfo.TwoLetterISOLanguageName;
        if (language.Length != 0 && language != "iv")
        {
            return language;
        }

        // Under InvariantGlobalization every culture reports the invariant language "iv": the name still says which language it is.
        string name = cultureInfo.Name;
        int separator = name.IndexOfAny(NameSeparators);
        return (separator < 0 ? name : name.Substring(0, separator)).ToLowerInvariant();
    }

    private static bool IsBrazilian(string cultureName)
    {
        foreach (string part in cultureName.Split(NameSeparators))
        {
            if (string.Equals(part, "BR", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    // The rules below have no formula in KnownPluralFormulas; they are kept as GetText.NET had them, now evaluated on unsigned values.
    private static int OneTwoOther(long number)
    {
        ulong n = unchecked((ulong)number);
        return n == 1UL ? 0 : n == 2UL ? 1 : 2;
    }

    private static int Macedonian(long number)
    {
        ulong n = unchecked((ulong)number);
        return n % 10UL == 1UL && n != 11UL ? 0 : 1;
    }

    private static int ZeroOneOther(long number)
    {
        ulong n = unchecked((ulong)number);
        return n == 0UL ? 0 : n == 1UL ? 1 : 2;
    }

    // As GetText.NET had it: the first test (n == 0 && n == 1) is never true, so form 0 is never chosen.
    private static int Tachelhit(long number)
    {
        ulong n = unchecked((ulong)number);
        return n >= 2UL && n <= 10UL ? 1 : 2;
    }

    private static int CentralAtlasTamazight(long number)
    {
        ulong n = unchecked((ulong)number);
        return n == 0UL || n == 1UL || (n >= 11UL && n <= 99UL) ? 0 : 1;
    }

    private static int Manx(long number)
    {
        ulong n = unchecked((ulong)number);
        return n % 10UL == 1UL || n % 10UL == 2UL || n % 20UL == 0UL ? 0 : 1;
    }
}