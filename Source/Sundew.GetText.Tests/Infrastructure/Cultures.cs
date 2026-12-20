// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Cultures.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Infrastructure;

using System.Globalization;

/// <summary>
/// The cultures of the test catalogs.
/// </summary>
public static class Cultures
{
    /// <summary>Gets Danish.</summary>
    public static CultureInfo Danish { get; } = CultureInfo.GetCultureInfo("da");

    /// <summary>Gets French.</summary>
    public static CultureInfo French { get; } = CultureInfo.GetCultureInfo("fr");

    /// <summary>Gets Canadian French, which has no catalog of its own.</summary>
    public static CultureInfo CanadianFrench { get; } = CultureInfo.GetCultureInfo("fr-CA");

    /// <summary>Gets German.</summary>
    public static CultureInfo German { get; } = CultureInfo.GetCultureInfo("de");

    /// <summary>Gets Austrian German, which has no catalog of its own.</summary>
    public static CultureInfo AustrianGerman { get; } = CultureInfo.GetCultureInfo("de-AT");

    /// <summary>Gets Russian.</summary>
    public static CultureInfo Russian { get; } = CultureInfo.GetCultureInfo("ru");

    /// <summary>Gets English, which has no catalog (the msgids are English).</summary>
    public static CultureInfo English { get; } = CultureInfo.GetCultureInfo("en");

    /// <summary>Gets US English.</summary>
    public static CultureInfo UsEnglish { get; } = CultureInfo.GetCultureInfo("en-US");

    /// <summary>Gets Japanese, which has no catalog.</summary>
    public static CultureInfo Japanese { get; } = CultureInfo.GetCultureInfo("ja");

    /// <summary>
    /// Gets a culture of the test catalogs by name.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The culture.</returns>
    public static CultureInfo Get(string name)
    {
        return CultureInfo.GetCultureInfo(name);
    }
}
