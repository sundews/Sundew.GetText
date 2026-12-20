// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IPluralRuleTextParser.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural;

using System;

/// <summary>
/// Represents a plural rule generator that can generate plural rules based on parsed text.
/// </summary>
public interface IPluralRuleTextParser : IPluralRuleGenerator
{
    /// <summary>
    /// Sets a plural rule text representation that needs to be parsed.
    /// </summary>
    /// <param name="pluralRuleText">Plural rule text representation.</param>
    void SetPluralRuleText(string? pluralRuleText);
}