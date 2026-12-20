// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IPluralRuleGenerator.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural;

using System.Globalization;

/// <summary>
/// Plural rule generator.
/// </summary>
public interface IPluralRuleGenerator
{
    /// <summary>
    /// Creates a plural rule for given culture.
    /// </summary>
    /// <param name="cultureInfo">The culture to create the plural rule for.</param>
    /// <returns>The plural rule.</returns>
    IPluralRule CreateRule(CultureInfo cultureInfo);
}