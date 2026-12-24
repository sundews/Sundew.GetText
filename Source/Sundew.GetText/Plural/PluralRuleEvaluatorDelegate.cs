// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralRuleEvaluatorDelegate.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural;

/// <summary>
/// Evaluates a number to a plural form index; used by <see cref="PluralRule"/>.
/// </summary>
/// <param name="number">The number to evaluate.</param>
/// <returns>Plural form index.</returns>
public delegate int PluralRuleEvaluatorDelegate(long number);