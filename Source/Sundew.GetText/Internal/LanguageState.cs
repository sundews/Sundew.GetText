// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LanguageState.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.Globalization;

/// <summary>
/// The language of a <see cref="LocalizationManager"/> at one point in time: the culture, a version that changes with every
/// culture change, and the culture names that lookups try in order.
/// </summary>
/// <remarks>
/// The manager replaces the whole state on a change, so a lookup that reads the state once never mixes two cultures.
/// </remarks>
internal sealed class LanguageState
{
    public LanguageState(CultureInfo culture, int version)
    {
        this.Culture = culture;
        this.Version = version;
        this.Names = CultureNames.For(culture);
    }

    public CultureInfo Culture { get; }

    public int Version { get; }

    public string[] Names { get; }
}
