// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralFormsOption.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Languages;

using System;
using System.Globalization;
using Sundew.GetText.Plural.Formulas;

/// <summary>
/// Checks a <c>Plural-Forms</c> given on the command line as <c>msgfmt -c</c> does, with the run time's parser.
/// </summary>
internal static class PluralFormsOption
{
    // Each form is a line in every plural entry, so a mistyped number must not fill the disk. The languages of the table have at most 6.
    private const int MostForms = 10;

    /// <summary>
    /// Reads the value of <c>--plural-forms</c>.
    /// </summary>
    /// <param name="value">The value, such as <c>nplurals=2; plural=(n != 1);</c>.</param>
    /// <returns>The header value, written as gettext writes it.</returns>
    /// <exception cref="SgxInputException">The value is not a <c>Plural-Forms</c>, its formula cannot be read, or the formula gives a form
    /// that <c>nplurals</c> does not count, or <c>nplurals</c> is more than any language has.</exception>
    public static string Parse(string value)
    {
        if (!PluralFormsHeader.TryRead(value, out var pluralCount, out var formula))
        {
            throw Error(value, "it must be of the form \"nplurals=2; plural=(n != 1);\"");
        }

        if (pluralCount > MostForms)
        {
            throw Error(value, string.Create(CultureInfo.InvariantCulture, $"nplurals can be at most {MostForms}; no language has {pluralCount} forms"));
        }

        PluralNode root;
        try
        {
            root = PluralFormulaParser.Parse(formula!);
        }
        catch (FormatException exception)
        {
            throw Error(value, exception.Message.TrimEnd('.'));
        }

        for (var n = 0UL; n <= PluralFormula.LastCheckedValue; n++)
        {
            ulong form;
            try
            {
                form = PluralFormula.Evaluate(root, n);
            }
            catch (DivideByZeroException)
            {
                throw Error(value, "the formula divides by zero for n=" + n.ToString(CultureInfo.InvariantCulture));
            }

            if (form >= (ulong)pluralCount)
            {
                throw Error(value, string.Create(CultureInfo.InvariantCulture, $"the formula gives form {form} for n={n}, but nplurals={pluralCount} allows 0 to {pluralCount - 1}"));
            }
        }

        return "nplurals=" + pluralCount.ToString(CultureInfo.InvariantCulture) + "; plural=" + formula + ";";
    }

    private static SgxInputException Error(string value, string problem)
    {
        return new SgxInputException("--plural-forms '" + value + "': " + problem + ".");
    }
}
