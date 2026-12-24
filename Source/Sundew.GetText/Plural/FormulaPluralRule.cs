// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FormulaPluralRule.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural;

using System.Globalization;

/// <summary>
/// A plural rule over the evaluator of a gettext formula: a built-in method, a generated method or a compiled closure.
/// </summary>
/// <remarks>
/// The evaluator returns the plural form index, or -1 when the value of the formula does not fit an <see cref="int"/>.
/// The index is not checked against <see cref="NumPlurals"/>: an index out of range makes the manager fall back, and <see cref="Catalog"/> throw.
/// </remarks>
internal sealed class FormulaPluralRule : IPluralRule
{
    private readonly PluralRuleEvaluatorDelegate evaluate;

    /// <summary>
    /// Initializes a new instance of the <see cref="FormulaPluralRule"/> class.
    /// </summary>
    /// <param name="numPlurals">The number of plural forms.</param>
    /// <param name="formula">The normalized formula, for diagnostics.</param>
    /// <param name="evaluate">The evaluator.</param>
    public FormulaPluralRule(int numPlurals, string formula, PluralRuleEvaluatorDelegate evaluate)
    {
        this.NumPlurals = numPlurals;
        this.Formula = formula;
        this.evaluate = evaluate;
    }

    /// <summary>
    /// Gets the number of plural forms.
    /// </summary>
    public int NumPlurals { get; }

    /// <summary>
    /// Gets the normalized formula.
    /// </summary>
    public string Formula { get; }

    /// <summary>
    /// Evaluates a count and returns the plural form index.
    /// </summary>
    /// <param name="number">The count; evaluated as unsigned, as in gettext.</param>
    /// <returns>The plural form index, or -1 when the value of the formula does not fit an <see cref="int"/>.</returns>
    public int Evaluate(long number) => this.evaluate(number);

    /// <summary>
    /// Returns the Plural-Forms text of the rule.
    /// </summary>
    /// <returns>The text, such as <c>nplurals=2; plural=n!=1</c>.</returns>
    public override string ToString() => "nplurals=" + this.NumPlurals.ToString(CultureInfo.InvariantCulture) + "; plural=" + this.Formula;
}
