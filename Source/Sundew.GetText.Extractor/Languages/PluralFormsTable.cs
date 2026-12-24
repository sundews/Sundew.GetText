// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralFormsTable.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Languages;

using System;
using System.Collections.Generic;

/// <summary>
/// The <c>Plural-Forms</c> of the languages: gettext's own, as its <c>msginit</c> writes them, and for the languages it knows no rule for,
/// the cardinal rules of Unicode CLDR for whole numbers, their categories numbered in the order zero, one, two, few, many, other.
/// </summary>
/// <remarks>
/// A category that whole numbers never use has no form. CLDR's <c>many</c> for whole millions is left out for Ladin, Sicilian and Venetian
/// (<c>lld</c>, <c>scn</c>, <c>vec</c>), as gettext leaves it out for French and Spanish.
/// </remarks>
internal static class PluralFormsTable
{
    private const string OneForm = "nplurals=1; plural=0;";
    private const string OneIsSingular = "nplurals=2; plural=(n != 1);";
    private const string ZeroAndOneAreSingular = "nplurals=2; plural=(n > 1);";
    private const string OneTwoOther = "nplurals=3; plural=n==1 ? 0 : n==2 ? 1 : 2;";
    private const string EastSlavic = "nplurals=3; plural=(n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2);";
    private const string Czech = "nplurals=3; plural=(n==1) ? 0 : (n>=2 && n<=4) ? 1 : 2;";
    private const string Slovenian = "nplurals=4; plural=(n%100==1 ? 0 : n%100==2 ? 1 : n%100==3 || n%100==4 ? 2 : 3);";
    private const string Arabic = "nplurals=6; plural=(n==0 ? 0 : n==1 ? 1 : n==2 ? 2 : n%100>=3 && n%100<=10 ? 3 : n%100>=11 ? 4 : 5);";
    private const string ZeroOneOther = "nplurals=3; plural=(n==0 ? 0 : n==1 ? 1 : 2);";
    private const string EndsInOne = "nplurals=2; plural=(n%10!=1 || n%100==11);";
    private const string EndsInFourSixNine = "nplurals=2; plural=(n%10==4 || n%10==6 || n%10==9);";

    private static readonly Dictionary<string, string> Rules = CreateRules();

    /// <summary>
    /// Gets the names of the table, as gettext writes them: languages, and regions with a rule of their own (<c>pt_BR</c>).
    /// </summary>
    public static IReadOnlyCollection<string> Names => Rules.Keys;

    /// <summary>
    /// Gets the <c>Plural-Forms</c> of a language: the region's own (<c>pt-BR</c>), else the language's.
    /// </summary>
    /// <param name="language">The language.</param>
    /// <returns>The header value, or <see langword="null"/> when sgx knows no rule.</returns>
    public static string? Find(LanguageName language)
    {
        return Rules.TryGetValue(language.GettextName, out var rule) || Rules.TryGetValue(language.Language, out rule) ? rule : null;
    }

    /// <summary>
    /// Determines whether a language has a rule.
    /// </summary>
    /// <param name="language">The language code, without script and region.</param>
    /// <returns><see langword="true"/> when it has one.</returns>
    public static bool HasLanguage(string language)
    {
        return Rules.ContainsKey(language);
    }

    private static Dictionary<string, string> CreateRules()
    {
        var rules = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // gettext's.
        Add(rules, OneForm, "ja ko vi");
        Add(rules, OneIsSingular, "bg ca da de el en eo es et fi fo he hu it nb nl nn no pt sv tr");
        Add(rules, ZeroAndOneAreSingular, "fr pt_BR");
        Add(rules, "nplurals=3; plural=(n%10==1 && n%100!=11 ? 0 : n != 0 ? 1 : 2);", "lv");
        Add(rules, OneTwoOther, "ga");
        Add(rules, "nplurals=3; plural=n==1 ? 0 : (n==0 || (n%100 > 0 && n%100 < 20)) ? 1 : 2;", "ro");
        Add(rules, "nplurals=3; plural=(n%10==1 && n%100!=11 ? 0 : n%10>=2 && (n%100<10 || n%100>=20) ? 1 : 2);", "lt");
        Add(rules, EastSlavic, "be hr ru sr uk");
        Add(rules, Czech, "cs sk");
        Add(rules, "nplurals=3; plural=(n==1 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2);", "pl");
        Add(rules, Slovenian, "sl");

        // CLDR's.
        Add(rules, OneForm, "bm bo dz hnj id ig ii jbo jv kde kea km lkt lo ms my nqo osa sah ses sg su th to tpi wo yo yue zh");
        Add(rules, OneIsSingular, "af an asa ast az bal bem bez brx ce cgg chr ckb dv ee eu fur fy gl gsw ha haw ia ie io jgo jmc ka kaj kcg kk kkj kl ks ksb ku ky lb lg lij lld mas mgo ml mn mr nah nd ne nnh nr ny nyn om or os pap ps rm rof rwk saq sc scn sd sdh seh sn so sq ss ssy st sw syr ta te teo tig tk tn ts ug ur uz ve vec vo vun wae xh xog yi");
        Add(rules, ZeroAndOneAreSingular, "ak am as bho bn csw doi fa ff gu guw hi hy kab kn kok ln mg nso pa pcm si ti wa zu");
        Add(rules, OneTwoOther, "iu naq sat se sma smi smj smn sms");
        Add(rules, EastSlavic, "bs");
        Add(rules, Slovenian, "dsb hsb");
        Add(rules, Arabic, "ar ars");
        Add(rules, ZeroOneOther, "blo cv ksh lag");
        Add(rules, EndsInOne, "is mk");
        Add(rules, EndsInFourSixNine, "ceb fil");
        Add(rules, "nplurals=5; plural=(n%10==1 && n%100!=11 && n%100!=71 && n%100!=91 ? 0 : n%10==2 && n%100!=12 && n%100!=72 && n%100!=92 ? 1 : (n%10==3 || n%10==4 || n%10==9) && (n%100<10 || n%100>19) && (n%100<70 || n%100>79) && n%100<90 ? 2 : n!=0 && n%1000000==0 ? 3 : 4);", "br");
        Add(rules, "nplurals=6; plural=(n==0 ? 0 : n==1 ? 1 : n==2 ? 2 : n==3 ? 3 : n==6 ? 4 : 5);", "cy");
        Add(rules, "nplurals=4; plural=(n==1 || n==11 ? 0 : n==2 || n==12 ? 1 : n>2 && n<20 ? 2 : 3);", "gd");
        Add(rules, "nplurals=4; plural=(n%10==1 ? 0 : n%10==2 ? 1 : n%20==0 ? 2 : 3);", "gv");
        Add(rules, "nplurals=6; plural=(n==0 ? 0 : n==1 ? 1 : n%20==2 || (n%1000==0 && ((n%100000>=1000 && n%100000<=20000) || n%100000==40000 || n%100000==60000 || n%100000==80000)) || n%1000000==100000 ? 2 : n%20==3 ? 3 : n%20==1 ? 4 : 5);", "kw");
        Add(rules, "nplurals=5; plural=(n==1 ? 0 : n==2 ? 1 : n==0 || (n%100>=3 && n%100<=10) ? 2 : n%100>=11 && n%100<=19 ? 3 : 4);", "mt");
        Add(rules, "nplurals=3; plural=(n%10==0 || (n%100>=11 && n%100<=19) ? 0 : n%10==1 ? 1 : 2);", "prg");
        Add(rules, "nplurals=4; plural=(n%10==1 && n%100!=11 ? 0 : n==2 ? 1 : n%10>=2 && (n%100<11 || n%100>19) ? 2 : 3);", "sgs");
        Add(rules, "nplurals=3; plural=(n<=1 ? 0 : n<=10 ? 1 : 2);", "shi");
        Add(rules, "nplurals=2; plural=(n>1 && (n<11 || n>99));", "tzm");
        return rules;
    }

    private static void Add(Dictionary<string, string> rules, string rule, string names)
    {
        foreach (var name in names.Split(' '))
        {
            rules.Add(name, rule);
        }
    }
}
