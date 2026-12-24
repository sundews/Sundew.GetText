// --------------------------------------------------------------------------------------------------------------------
// <copyright file="KnownCultures.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// Tells the names of cultures from the other names in the path of a catalog.
/// </summary>
/// <remarks>
/// With ICU, .NET creates a culture for almost every well-formed name (app and src, but not Catalogs), and with InvariantGlobalization for
/// Catalogs too, so that a culture can be created says nothing.
/// </remarks>
internal static class KnownCultures
{
    // The languages of ISO 639-1, of ICU and of the plural rules of gettext and CLDR, and qps, the pseudo languages of Windows (qps-ploc). They are
    // listed because .NET has no data for some of them, and none at all under InvariantGlobalization.
    private const string LanguageCodes =
        "aa ab ae af agq ak am an ar arn ars as asa ast av ay az ba bal bas be bem bez bg bgc bh bho bi bin blo bm bn bo br brx bs byn ca ccp ce ceb " +
        "cgg ch chr ckb co cr cs csw cu cv cy da dav de dje doi dsb dua dv dyo dz ebu ee el en eo es et eu ewo fa ff fi fil fj fo fr fur fy ga gd gl gn " +
        "gsw gu guw guz gv ha haw he hi hnj ho hr hsb ht hu hy hz ia ibb id ie ig ii ik io is it iu ja jbo jgo jmc jv ka kab kaj kam kcg kde kea kg kgp " +
        "khq ki kj kk kkj kl kln km kn ko kok kr ks ksb ksf ksh ku kv kw ky la lag lb lg li lij lkt lld ln lo lrc lt lu luo luy lv mai mas mer mfe mg " +
        "mgh mgo mh mi mk ml mn mni mo moh mr ms mt mua my mzn na nah naq nb nd nds ne ng nl nmg nn nnh no nqo nr nso nus nv ny nyn oc oj om or os osa " +
        "pa pap pcm pi pl prg ps pt qps qu quc raj rm rn ro rof ru rw rwk sa sah saq sat sbp sc scn sd sdh se seh ses sg sgs sh shi si sk sl sm sma smi " +
        "smj smn sms sn so sq sr ss ssy st su sv sw syr ta te teo tg th ti tig tk tl tn to tpi tr ts tt tw twq ty tzm ug uk ur uz vai ve vec vi vo vun " +
        "wa wae wal wo xh xog yav yi yo yrl yue za zgh zh zu";

    private static readonly HashSet<string> Languages = new HashSet<string>(LanguageCodes.Split(' '), StringComparer.OrdinalIgnoreCase);
    private static readonly bool HasCultureData = TryGet("en-US")?.Parent.Name.Length > 0;

    /// <summary>
    /// Gets the culture name of a folder or file that a catalog lookup finds by its culture: fr-CA for fr-CA and fr_CA.
    /// </summary>
    /// <param name="spelling">The name of the folder, or of the file without its extension.</param>
    /// <returns>The culture name, or <see langword="null"/> when it is not the name of a culture, as for Catalogs, or a lookup does not find it.</returns>
    public static string? GetName(string spelling)
    {
        var name = spelling.Replace('_', '-');
        if (!string.Equals(name, spelling, StringComparison.Ordinal) && spelling.Contains('-'))
        {
            // A lookup tries zh-Hant-TW and zh_Hant_TW, not a mix.
            return null;
        }

        var parts = name.Split('-');
        return HasFormOfCulture(parts) && IsLanguage(parts[0]) ? name : null;
    }

    /// <summary>
    /// Gets the culture with the specified name.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>
    /// The culture, or <see langword="null"/> when .NET does not create it, as for every name under InvariantGlobalization with predefined
    /// cultures only, or gives it another name, by which its catalog is not found.
    /// </returns>
    public static CultureInfo? TryGet(string name)
    {
        try
        {
            var culture = CultureInfo.GetCultureInfo(name);
            return culture.Name.Length != 0 && string.Equals(culture.Name, name, StringComparison.OrdinalIgnoreCase) ? culture : null;
        }
        catch (CultureNotFoundException)
        {
            return null;
        }
    }

    private static bool IsLanguage(string code)
    {
        if (Languages.Contains(code))
        {
            return true;
        }

#if NET8_0_OR_GREATER
        if (HasCultureData)
        {
            // One that a newer ICU knows.
            try
            {
                return CultureInfo.GetCultureInfo(code, true).Name.Length != 0;
            }
            catch (CultureNotFoundException)
            {
                return false;
            }
        }
#endif

        return false;
    }

    /// <summary>
    /// Determines whether the parts are language[-Script][-REGION][-variant], as BCP 47 has them.
    /// </summary>
    private static bool HasFormOfCulture(string[] parts)
    {
        if (parts[0].Length is not (2 or 3) || !ConsistsOf(parts[0], IsLetter))
        {
            return false;
        }

        var index = 1;
        if (index < parts.Length && parts[index].Length == 4 && ConsistsOf(parts[index], IsLetter))
        {
            index++;
        }

        if (index < parts.Length && ((parts[index].Length == 2 && ConsistsOf(parts[index], IsLetter)) || (parts[index].Length == 3 && ConsistsOf(parts[index], IsDigit))))
        {
            index++;
        }

        while (index < parts.Length && (parts[index].Length is >= 5 and <= 8 || (parts[index].Length == 4 && IsDigit(parts[index][0]))) && ConsistsOf(parts[index], static x => IsLetter(x) || IsDigit(x)))
        {
            index++;
        }

        return index == parts.Length;
    }

    private static bool ConsistsOf(string text, Func<char, bool> isExpected)
    {
        foreach (var character in text)
        {
            if (!isExpected(character))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsLetter(char character)
    {
        return character is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z');
    }

    private static bool IsDigit(char character)
    {
        return character is >= '0' and <= '9';
    }
}
