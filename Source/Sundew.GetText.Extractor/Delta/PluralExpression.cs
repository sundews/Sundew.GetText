// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralExpression.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Delta;

using System;
using Sundew.GetText.Extractor.Languages;
using Sundew.GetText.Plural.Formulas;

/// <summary>
/// The <c>plural=</c> expression of a <c>Plural-Forms</c> header, evaluated the way <c>msgfmt -c</c> does to decide which plural forms must
/// hold every placeholder: a form used for more than four values of n in 0 to 1000 must, a form used for at most four (msgstr[0] of
/// <c>n != 1</c>) need not.
/// </summary>
internal static class PluralExpression
{
    private const int RareUses = 4;

    /// <summary>
    /// Finds the plural forms whose translations must hold every placeholder of msgid_plural.
    /// </summary>
    /// <param name="pluralForms">The <c>Plural-Forms</c> header, or <see langword="null"/>.</param>
    /// <param name="pluralCount">nplurals.</param>
    /// <returns>One value per form: <see langword="true"/> when the form must hold every placeholder; every form when the expression
    /// cannot be read.</returns>
    public static bool[] GetStrictForms(string? pluralForms, int pluralCount)
    {
        var strict = new bool[pluralCount];
        var uses = pluralForms is null ? null : CountUses(pluralForms, pluralCount);
        for (var form = 0; form < pluralCount; form++)
        {
            strict[form] = uses is null || uses[form] > RareUses;
        }

        return strict;
    }

    private static int[]? CountUses(string pluralForms, int pluralCount)
    {
        // The caller has read nplurals; a header without it still has an expression.
        PluralFormsHeader.TryRead(pluralForms, out _, out var formula);
        if (formula is null)
        {
            return null;
        }

        try
        {
            var root = PluralFormulaParser.Parse(formula);
            var uses = new int[pluralCount];
            for (var n = 0UL; n <= PluralFormula.LastCheckedValue; n++)
            {
                var form = PluralFormula.Evaluate(root, n);
                if (form >= (ulong)pluralCount)
                {
                    return null;
                }

                uses[form]++;
            }

            return uses;
        }
        catch (Exception exception) when (exception is FormatException or DivideByZeroException)
        {
            return null;
        }
    }
}
