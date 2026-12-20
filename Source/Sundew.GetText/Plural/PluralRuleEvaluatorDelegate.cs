// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralRuleEvaluatorDelegate.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural;

/// <summary>
/// Represents a plural rule evaluation delegate used in the DefaultPluralRule.
/// </summary>
/// <param name="number">Number whitch needs to be evaluated.</param>
/// <returns>Plural form index.</returns>
public delegate int PluralRuleEvaluatorDelegate(long number);