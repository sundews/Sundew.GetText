// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralForms.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Sundew.GetText.Plural.Formulas;

/// <summary>
/// A parsed Plural-Forms header, such as <c>nplurals=3; plural=n%10==1 &amp;&amp; n%100!=11 ? 0 : n%10&gt;=2 &amp;&amp; n%10&lt;=4 &amp;&amp; (n%100&lt;10 || n%100&gt;=20) ? 1 : 2;</c>.
/// </summary>
/// <remarks>
/// The header decides the plural forms of a catalog regardless of its culture, so plural forms also work when the culture data is missing (InvariantGlobalization).
/// </remarks>
public sealed class PluralForms
{
    private readonly IPluralRule rule;

    private PluralForms(int numPlurals, string formula, IPluralRule rule)
    {
        this.NumPlurals = numPlurals;
        this.Formula = formula;
        this.rule = rule;
    }

    /// <summary>
    /// Gets the number of plural forms, the value of <c>nplurals=</c>.
    /// </summary>
    public int NumPlurals { get; }

    /// <summary>
    /// Gets the formula: the text after <c>plural=</c>, without the trailing <c>;</c>.
    /// </summary>
    public string Formula { get; }

    /// <summary>
    /// Parses the value of a Plural-Forms header.
    /// </summary>
    /// <param name="header">The header value, such as <c>nplurals=2; plural=(n != 1);</c>.</param>
    /// <returns>The parsed header.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="header"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><c>nplurals=</c> is missing or not a positive integer, <c>plural=</c> is missing, or the formula is not a valid plural formula.</exception>
    public static PluralForms Parse(string header)
    {
        if (header == null)
        {
            throw new ArgumentNullException(nameof(header));
        }

        if (!PluralFormsHeader.TryRead(header, out var numPlurals, out var formula))
        {
            throw new FormatException(
                numPlurals <= 0
                    ? string.Format(CultureInfo.InvariantCulture, "The Plural-Forms header \"{0}\" has no 'nplurals=' with a positive integer.", header)
                    : string.Format(CultureInfo.InvariantCulture, "The Plural-Forms header \"{0}\" has no 'plural=' formula.", header));
        }

        return new PluralForms(numPlurals, formula!, PluralRules.FromFormula(numPlurals, formula!));
    }

    /// <summary>
    /// Tries to parse the value of a Plural-Forms header.
    /// </summary>
    /// <param name="header">The header value, such as <c>nplurals=2; plural=(n != 1);</c>.</param>
    /// <param name="pluralForms">The parsed header, or <see langword="null"/> when it is malformed.</param>
    /// <returns><see langword="true"/> when the header was parsed.</returns>
    public static bool TryParse(string? header, [NotNullWhen(true)] out PluralForms? pluralForms)
    {
        pluralForms = null;
        if (header == null)
        {
            return false;
        }

        try
        {
            pluralForms = Parse(header);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>
    /// Creates the plural rule of the header. The rule is cached per formula, so this returns the same instance every time.
    /// </summary>
    /// <returns>The plural rule.</returns>
    public IPluralRule CreateRule() => this.rule;

    /// <summary>
    /// Returns the header text.
    /// </summary>
    /// <returns>The text, such as <c>nplurals=2; plural=(n != 1);</c>.</returns>
    public override string ToString() => "nplurals=" + this.NumPlurals.ToString(CultureInfo.InvariantCulture) + "; plural=" + this.Formula + ";";
}
