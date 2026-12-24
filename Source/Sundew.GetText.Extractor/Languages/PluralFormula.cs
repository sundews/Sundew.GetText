// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralFormula.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Languages;

using System;
using Sundew.GetText.Plural.Formulas;

/// <summary>
/// Evaluates a plural formula to check it as <c>msgfmt -c</c> does. Unlike the run time, for which a division by zero yields 0, it reports one.
/// </summary>
internal static class PluralFormula
{
    /// <summary>
    /// The last number <c>msgfmt -c</c> evaluates a formula for, starting at 0.
    /// </summary>
    public const ulong LastCheckedValue = 1000;

    /// <summary>
    /// Evaluates a formula for a number.
    /// </summary>
    /// <param name="node">The parsed formula.</param>
    /// <param name="n">The number.</param>
    /// <returns>The plural form.</returns>
    /// <exception cref="DivideByZeroException">The formula divides by zero for the number.</exception>
    public static ulong Evaluate(PluralNode node, ulong n)
    {
        // Unsigned, as gettext evaluates unsigned long int n.
        switch (node.Operator)
        {
            case PluralOperator.N:
                return n;
            case PluralOperator.Number:
                return node.Value;
            case PluralOperator.Not:
                return ToNumber(Evaluate(node.First, n) == 0);
            case PluralOperator.And:
                return ToNumber(Evaluate(node.First, n) != 0 && Evaluate(node.Second, n) != 0);
            case PluralOperator.Or:
                return ToNumber(Evaluate(node.First, n) != 0 || Evaluate(node.Second, n) != 0);
            case PluralOperator.Conditional:
                return Evaluate(Evaluate(node.First, n) != 0 ? node.Second : node.Third, n);
        }

        var left = Evaluate(node.First, n);
        var right = Evaluate(node.Second, n);
        return node.Operator switch
        {
            PluralOperator.Multiply => unchecked(left * right),
            PluralOperator.Divide => left / right,
            PluralOperator.Modulo => left % right,
            PluralOperator.Add => unchecked(left + right),
            PluralOperator.Subtract => unchecked(left - right),
            PluralOperator.Less => ToNumber(left < right),
            PluralOperator.Greater => ToNumber(left > right),
            PluralOperator.LessOrEqual => ToNumber(left <= right),
            PluralOperator.GreaterOrEqual => ToNumber(left >= right),
            PluralOperator.Equal => ToNumber(left == right),
            PluralOperator.NotEqual => ToNumber(left != right),
            _ => throw new InvalidOperationException("Unknown plural operator " + node.Operator + "."),
        };
    }

    private static ulong ToNumber(bool value)
    {
        return value ? 1UL : 0UL;
    }
}
