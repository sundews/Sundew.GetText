// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AstPluralRuleGenerator.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural;

using System;
using System.Globalization;
using System.Text.RegularExpressions;

using Sundew.GetText.Plural.Ast;

/// <summary>
/// Plural rule generator that can parse a string that contains a plural rule and generate an AstPluralRule from it.
/// </summary>
public partial class AstPluralRuleGenerator : DefaultPluralRuleGenerator, IPluralRuleTextParser
{
    // Not RegexOptions.Compiled: it emits IL, which NativeAOT cannot (it falls back to the interpreter); net8.0 and up generate the regexes at build time.
    private const string NPluralsPattern = @"(nplurals=(?<nplurals>\d+))";
    private const string PluralPattern = @"(plural=(?<plural>[^;\n]+))";
#if !NET8_0_OR_GREATER
    private static readonly Regex NPluralsRegex = new Regex(NPluralsPattern, RegexOptions.IgnoreCase);
    private static readonly Regex PluralRegex = new Regex(PluralPattern, RegexOptions.IgnoreCase);
#endif

    /// <summary>
    /// Gets a plural rule text.
    /// </summary>
    protected string? PluralRuleText { get; private set; }

    /// <summary>
    /// Gets or sets an instance of the <see cref="AstTokenParser"/> class that will be used to parse a plural rule string into an abstract syntax tree.
    /// </summary>
    public AstTokenParser Parser { get; protected set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="AstPluralRuleGenerator"/> class with no plural rule text using default AstTokenParser.
    /// </summary>
    public AstPluralRuleGenerator()
        : this(new AstTokenParser())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AstPluralRuleGenerator"/> class with no plural rule text using given AstTokenParser.
    /// </summary>
    /// <param name="parser">The parser that parses the plural formula into an abstract syntax tree.</param>
    public AstPluralRuleGenerator(AstTokenParser parser)
    {
        this.Parser = parser;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AstPluralRuleGenerator"/> class using default AstTokenParser and sets a plural rule text.
    /// </summary>
    /// <param name="pluralRuleText">The plural rule text, such as the value of the Plural-Forms header.</param>
    public AstPluralRuleGenerator(string? pluralRuleText)
        : this()
    {
        this.SetPluralRuleText(pluralRuleText);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AstPluralRuleGenerator"/> class using given AstTokenParser and sets a plural rule text.
    /// </summary>
    /// <param name="pluralRuleText">The plural rule text, such as the value of the Plural-Forms header.</param>
    /// <param name="parser">The parser that parses the plural formula into an abstract syntax tree.</param>
    public AstPluralRuleGenerator(string? pluralRuleText, AstTokenParser parser)
        : this(parser)
    {
        this.SetPluralRuleText(pluralRuleText);
    }

    /// <summary>
    /// Sets a plural rule text representation that needs to be parsed.
    /// </summary>
    /// <param name="pluralRuleText">Plural rule text representation.</param>
    public void SetPluralRuleText(string? pluralRuleText)
    {
        this.PluralRuleText = pluralRuleText;
    }

    /// <summary>
    /// Creates a plural rule for given culture.
    /// </summary>
    /// <param name="cultureInfo">The culture.</param>
    /// <returns>The plural rule.</returns>
    public override IPluralRule CreateRule(CultureInfo cultureInfo)
    {
        if (this.PluralRuleText != null)
        {
            int numPlurals = ParseNumPlurals(this.PluralRuleText);
            string plural = ParsePluralFormulaText(this.PluralRuleText);
            Token astRoot = this.Parser.Parse(plural);

            return new AstPluralRule(numPlurals, astRoot);
        }

        return base.CreateRule(cultureInfo);
    }

    /// <summary>
    /// Parses value of the 'nplurals' parameter from the plural rule text.
    /// </summary>
    /// <param name="input">The plural rule text.</param>
    /// <returns>The number of plural forms.</returns>
    public static int ParseNumPlurals(string input)
    {
        Match match = GetNPluralsRegex().Match(input);
        if (!match.Success)
        {
            throw new FormatException("Failed to parse 'nplurals' parameter from the plural rule text: invalid format");
        }

        return int.Parse(match.Groups["nplurals"].Value, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Parses value of the 'plural' parameter from the plural rule text.
    /// </summary>
    /// <param name="input">The plural rule text.</param>
    /// <returns>The plural formula.</returns>
    public static string ParsePluralFormulaText(string input)
    {
        Match match = GetPluralRegex().Match(input);
        if (!match.Success)
        {
            throw new FormatException("Failed to parse 'plural' parameter from the plural rule text: invalid format");
        }

        return match.Groups["plural"].Value;
    }

#if NET8_0_OR_GREATER
    [GeneratedRegex(NPluralsPattern, RegexOptions.IgnoreCase)]
    private static partial Regex GetNPluralsRegex();

    [GeneratedRegex(PluralPattern, RegexOptions.IgnoreCase)]
    private static partial Regex GetPluralRegex();
#else
    private static Regex GetNPluralsRegex() => NPluralsRegex;

    private static Regex GetPluralRegex() => PluralRegex;
#endif
}