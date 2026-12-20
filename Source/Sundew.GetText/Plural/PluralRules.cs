// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralRules.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using Sundew.GetText.Plural.Formulas;

/// <summary>
/// Creates plural rules from gettext plural formulas, such as the formula of a catalog's Plural-Forms header.
/// </summary>
/// <remarks>
/// <para>A formula is evaluated by, in this order: a method registered by generated code (the optional plural rule generator), a built-in
/// method for the standard gettext formulas, or nested delegates compiled from the parsed formula. All three are NativeAOT-safe and evaluate
/// the count as unsigned, as gettext does.</para>
/// <para>Formulas are looked up by their normalized text first (no parsing) and then by their canonical text, so spellings that differ only
/// in whitespace and parentheses share one evaluator. A formula is parsed at most once per process and every result is cached.</para>
/// </remarks>
public static class PluralRules
{
    private static readonly ConcurrentDictionary<string, PluralRuleEvaluatorDelegate> Registrations = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, Resolution> Resolutions = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<(int NumPlurals, string Formula), IPluralRule> Rules = new();

    /// <summary>
    /// Gets the plural rule for a formula.
    /// </summary>
    /// <param name="numPlurals">The number of plural forms, the value of <c>nplurals=</c>.</param>
    /// <param name="formula">The formula, the text after <c>plural=</c>, such as <c>(n != 1)</c>.</param>
    /// <returns>The plural rule, the same instance for the same number of forms and normalized formula. Its <see cref="IPluralRule.Evaluate"/>
    /// returns -1 when the value of the formula does not fit an <see cref="int"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="numPlurals"/> is not positive.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="formula"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="formula"/> is not a valid plural formula.</exception>
    public static IPluralRule FromFormula(int numPlurals, string formula)
    {
        if (numPlurals <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(numPlurals), numPlurals, "The number of plural forms must be positive.");
        }

        if (formula == null)
        {
            throw new ArgumentNullException(nameof(formula));
        }

        var key = PluralFormulaText.Normalize(formula);
        var resolution = Resolutions.GetOrAdd(key, static key => Resolve(key));
        return Rules.GetOrAdd((numPlurals, key), static (ruleKey, resolution) => new FormulaPluralRule(ruleKey.NumPlurals, ruleKey.Formula, resolution.Evaluate), resolution);
    }

    /// <summary>
    /// Registers a generated evaluator for a formula. Called by the module initializers the plural rule generator writes; not meant for application code.
    /// </summary>
    /// <remarks>
    /// The evaluator is registered under the normalized and the canonical text of the formula. A standard formula keeps its built-in method.
    /// A formula that was already compiled at run time is switched to the registered evaluator for rules created afterwards.
    /// The evaluator is held strongly for the lifetime of the process, so a plugin that registers formulas cannot be unloaded.
    /// </remarks>
    /// <param name="formula">The formula, as written in the Plural-Forms header.</param>
    /// <param name="evaluate">The evaluator: it evaluates the count as unsigned and returns the plural form index, or -1 when the value does not fit an <see cref="int"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="formula"/> or <paramref name="evaluate"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException"><paramref name="formula"/> is not a valid plural formula.</exception>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void Register(string formula, PluralRuleEvaluatorDelegate evaluate)
    {
        if (formula == null)
        {
            throw new ArgumentNullException(nameof(formula));
        }

        if (evaluate == null)
        {
            throw new ArgumentNullException(nameof(evaluate));
        }

        var normalized = PluralFormulaText.Normalize(formula);
        var canonical = PluralFormulaText.Canonical(PluralFormulaParser.Parse(normalized));
        if (KnownPluralFormulas.Contains(canonical))
        {
            return;
        }

        Registrations[canonical] = evaluate;
        Registrations[normalized] = evaluate;

        var upgraded = new HashSet<string>(StringComparer.Ordinal);
        foreach (var pair in Resolutions)
        {
            if (pair.Value.Source != ResolutionSource.BuiltIn && pair.Value.Canonical == canonical)
            {
                Resolutions[pair.Key] = new Resolution(evaluate, ResolutionSource.Registered, canonical);
                upgraded.Add(pair.Key);
            }
        }

        if (upgraded.Count > 0)
        {
            foreach (var ruleKey in Rules.Keys)
            {
                if (upgraded.Contains(ruleKey.Formula))
                {
                    Rules.TryRemove(ruleKey, out _);
                }
            }
        }
    }

    /// <summary>
    /// Gets where the evaluator of a formula comes from, resolving and caching it like <see cref="FromFormula"/>.
    /// </summary>
    /// <param name="formula">The formula.</param>
    /// <returns>The source of the evaluator.</returns>
    /// <exception cref="FormatException"><paramref name="formula"/> is not a valid plural formula.</exception>
    internal static ResolutionSource GetSource(string formula)
    {
        if (formula == null)
        {
            throw new ArgumentNullException(nameof(formula));
        }

        return Resolutions.GetOrAdd(PluralFormulaText.Normalize(formula), static key => Resolve(key)).Source;
    }

    private static Resolution Resolve(string key)
    {
        if (Registrations.TryGetValue(key, out var registered))
        {
            return new Resolution(registered, ResolutionSource.Registered, null);
        }

        if (KnownPluralFormulas.ByCanonicalText.TryGetValue(key, out var known))
        {
            return new Resolution(known, ResolutionSource.BuiltIn, key);
        }

        var root = PluralFormulaParser.Parse(key);
        var canonical = PluralFormulaText.Canonical(root);
        if (Registrations.TryGetValue(canonical, out registered))
        {
            return new Resolution(registered, ResolutionSource.Registered, canonical);
        }

        if (KnownPluralFormulas.ByCanonicalText.TryGetValue(canonical, out known))
        {
            return new Resolution(known, ResolutionSource.BuiltIn, canonical);
        }

        return new Resolution(PluralFormulaCompiler.Compile(root), ResolutionSource.Compiled, canonical);
    }

    private sealed class Resolution
    {
        public Resolution(PluralRuleEvaluatorDelegate evaluate, ResolutionSource source, string? canonical)
        {
            this.Evaluate = evaluate;
            this.Source = source;
            this.Canonical = canonical;
        }

        public PluralRuleEvaluatorDelegate Evaluate { get; }

        public ResolutionSource Source { get; }

        public string? Canonical { get; }
    }
}
