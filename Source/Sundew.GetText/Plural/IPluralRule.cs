// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IPluralRule.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural;

/// <summary>
/// Represents a plural form rule which can generate a plural form index by given number.
/// </summary>
public interface IPluralRule
{
    /// <summary>
    /// Gets maximum number of plural forms supported.
    /// </summary>
    int NumPlurals { get; }

    /// <summary>
    /// Evaluates a number and returns a plural form index.
    /// </summary>
    /// <param name="number">Number which needs to be evaluated.</param>
    /// <returns>Plural form index.</returns>
    int Evaluate(long number);
}