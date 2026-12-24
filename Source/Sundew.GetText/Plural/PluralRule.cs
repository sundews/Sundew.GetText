// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralRule.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural;

using System;

/// <summary>
/// Default plural rule implementation which uses an evaluation delegate instance to evaluate a plural form.
/// </summary>
public class PluralRule : IPluralRule
{
    /// <summary>
    /// Evaluation delegate instance.
    /// </summary>
    private readonly PluralRuleEvaluatorDelegate evaluatorDelegate;

    /// <summary>
    /// Default plural rule instance.
    /// </summary>
    public static readonly PluralRule Default = new PluralRule(2, number => (number == 1) ? 0 : 1);

    /// <summary>
    /// Gets or sets maximum number of plural forms supported.
    /// </summary>
    public int NumPlurals { get; protected set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="PluralRule"/> class using specified maximum plural
    /// forms value and an evaluation delegate.
    /// </summary>
    /// <param name="numPlurals">The number of plural forms.</param>
    /// <param name="evaluatorDelegate">The delegate that evaluates the plural form index for a number.</param>
    public PluralRule(int numPlurals, PluralRuleEvaluatorDelegate evaluatorDelegate)
    {
        if (numPlurals <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(numPlurals));
        }

        this.NumPlurals = numPlurals;
        this.evaluatorDelegate = evaluatorDelegate ?? throw new ArgumentNullException(nameof(evaluatorDelegate));
    }

    /// <summary>
    /// Evaluates a number and returns a plural form index.
    /// </summary>
    /// <param name="number">Number which needs to be evaluated.</param>
    /// <returns>Plural form index.</returns>
    public virtual int Evaluate(long number)
    {
        return this.evaluatorDelegate?.Invoke(number) ?? -1;
    }
}