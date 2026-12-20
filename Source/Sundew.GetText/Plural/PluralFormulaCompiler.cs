// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralFormulaCompiler.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural;

using System;
using Sundew.GetText.Plural.Formulas;

/// <summary>
/// Compiles a parsed plural formula into nested delegates: the run-time path for a formula that is neither built in nor generated.
/// </summary>
/// <remarks>
/// <para>NativeAOT-safe (no Reflection.Emit, no expression trees). Values are unsigned 64-bit as in gettext (decision 21); comparisons,
/// <c>&amp;&amp;</c>, <c>||</c> and <c>!</c> yield 0 or 1; <c>&amp;&amp;</c> and <c>||</c> short-circuit; <c>?:</c> tests for non-zero;
/// division and remainder by zero yield 0. A result that does not fit an <see cref="int"/> becomes -1.</para>
/// <para>The common shapes (a conditional with constant results, <c>n op constant</c>, <c>n % constant op constant</c>) get their own closures,
/// which keeps an evaluation of a standard formula at about a dozen nanoseconds under NativeAOT.</para>
/// </remarks>
internal static class PluralFormulaCompiler
{
    /// <summary>
    /// Compiles a parsed formula.
    /// </summary>
    /// <param name="root">The root of the parsed formula.</param>
    /// <returns>The evaluator, which casts the count to <see cref="ulong"/> and returns the plural form index, or -1 when the value does not fit an <see cref="int"/>.</returns>
    public static PluralRuleEvaluatorDelegate Compile(PluralNode root)
    {
        if (root == null)
        {
            throw new ArgumentNullException(nameof(root));
        }

        var evaluate = Index(root);
        return number => evaluate(unchecked((ulong)number));
    }

    /// <summary>
    /// Converts the value of a formula to a plural form index.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The index, or -1 when it does not fit an <see cref="int"/>.</returns>
    internal static int ToIndex(ulong value) => value > int.MaxValue ? -1 : (int)value;

    private static Func<ulong, int> Index(PluralNode node)
    {
        switch (node.Operator)
        {
            case PluralOperator.Number:
            {
                int constant = ToIndex(node.Value);
                return _ => constant;
            }

            case PluralOperator.Conditional:
            {
                var condition = Bool(node.First);
                if (node.Second.Operator == PluralOperator.Number)
                {
                    int whenTrue = ToIndex(node.Second.Value);
                    if (node.Third.Operator == PluralOperator.Number)
                    {
                        int whenFalse = ToIndex(node.Third.Value);
                        return n => condition(n) ? whenTrue : whenFalse;
                    }

                    var rest = Index(node.Third);
                    return n => condition(n) ? whenTrue : rest(n);
                }

                var trueIndex = Index(node.Second);
                var falseIndex = Index(node.Third);
                return n => condition(n) ? trueIndex(n) : falseIndex(n);
            }

            default:
            {
                if (node.IsBoolean)
                {
                    var condition = Bool(node);
                    return n => condition(n) ? 1 : 0;
                }

                var value = Value(node);
                return n => ToIndex(value(n));
            }
        }
    }

    private static Func<ulong, ulong> Value(PluralNode node)
    {
        switch (node.Operator)
        {
            case PluralOperator.N:
                return n => n;

            case PluralOperator.Number:
            {
                ulong constant = node.Value;
                return _ => constant;
            }

            case PluralOperator.Conditional:
            {
                var condition = Bool(node.First);
                var whenTrue = Value(node.Second);
                var whenFalse = Value(node.Third);
                return n => condition(n) ? whenTrue(n) : whenFalse(n);
            }

            case PluralOperator.Add:
            case PluralOperator.Subtract:
            case PluralOperator.Multiply:
            case PluralOperator.Divide:
            case PluralOperator.Modulo:
                return Arithmetic(node);

            default:
            {
                var condition = Bool(node);
                return n => condition(n) ? 1UL : 0UL;
            }
        }
    }

    private static Func<ulong, ulong> Arithmetic(PluralNode node)
    {
        if (node.Second.Operator == PluralOperator.Number)
        {
            ulong constant = node.Second.Value;
            if (constant == 0UL && (node.Operator == PluralOperator.Divide || node.Operator == PluralOperator.Modulo))
            {
                return _ => 0UL;
            }

            if (node.First.Operator == PluralOperator.N)
            {
                switch (node.Operator)
                {
                    case PluralOperator.Add: return n => unchecked(n + constant);
                    case PluralOperator.Subtract: return n => unchecked(n - constant);
                    case PluralOperator.Multiply: return n => unchecked(n * constant);
                    case PluralOperator.Divide: return n => n / constant;
                    default: return n => n % constant;
                }
            }

            var left = Value(node.First);
            switch (node.Operator)
            {
                case PluralOperator.Add: return n => unchecked(left(n) + constant);
                case PluralOperator.Subtract: return n => unchecked(left(n) - constant);
                case PluralOperator.Multiply: return n => unchecked(left(n) * constant);
                case PluralOperator.Divide: return n => left(n) / constant;
                default: return n => left(n) % constant;
            }
        }

        var a = Value(node.First);
        var b = Value(node.Second);
        switch (node.Operator)
        {
            case PluralOperator.Add: return n => unchecked(a(n) + b(n));
            case PluralOperator.Subtract: return n => unchecked(a(n) - b(n));
            case PluralOperator.Multiply: return n => unchecked(a(n) * b(n));
            case PluralOperator.Divide: return n => Divide(a(n), b(n));
            default: return n => Remainder(a(n), b(n));
        }
    }

    private static Func<ulong, bool> Bool(PluralNode node)
    {
        switch (node.Operator)
        {
            case PluralOperator.And:
            {
                var a = Bool(node.First);
                var b = Bool(node.Second);
                return n => a(n) && b(n);
            }

            case PluralOperator.Or:
            {
                var a = Bool(node.First);
                var b = Bool(node.Second);
                return n => a(n) || b(n);
            }

            case PluralOperator.Not:
            {
                var a = Bool(node.First);
                return n => !a(n);
            }

            case PluralOperator.Less:
            case PluralOperator.Greater:
            case PluralOperator.LessOrEqual:
            case PluralOperator.GreaterOrEqual:
            case PluralOperator.Equal:
            case PluralOperator.NotEqual:
                return Comparison(node);

            default:
            {
                var value = Value(node);
                return n => value(n) != 0UL;
            }
        }
    }

    private static Func<ulong, bool> Comparison(PluralNode node)
    {
        if (node.Second.Operator == PluralOperator.Number)
        {
            ulong constant = node.Second.Value;
            if (node.First.Operator == PluralOperator.N)
            {
                switch (node.Operator)
                {
                    case PluralOperator.Less: return n => n < constant;
                    case PluralOperator.Greater: return n => n > constant;
                    case PluralOperator.LessOrEqual: return n => n <= constant;
                    case PluralOperator.GreaterOrEqual: return n => n >= constant;
                    case PluralOperator.Equal: return n => n == constant;
                    default: return n => n != constant;
                }
            }

            if (node.First.Operator == PluralOperator.Modulo && node.First.First.Operator == PluralOperator.N
                && node.First.Second.Operator == PluralOperator.Number && node.First.Second.Value != 0UL)
            {
                ulong modulus = node.First.Second.Value;
                switch (node.Operator)
                {
                    case PluralOperator.Less: return n => n % modulus < constant;
                    case PluralOperator.Greater: return n => n % modulus > constant;
                    case PluralOperator.LessOrEqual: return n => n % modulus <= constant;
                    case PluralOperator.GreaterOrEqual: return n => n % modulus >= constant;
                    case PluralOperator.Equal: return n => n % modulus == constant;
                    default: return n => n % modulus != constant;
                }
            }

            var left = Value(node.First);
            switch (node.Operator)
            {
                case PluralOperator.Less: return n => left(n) < constant;
                case PluralOperator.Greater: return n => left(n) > constant;
                case PluralOperator.LessOrEqual: return n => left(n) <= constant;
                case PluralOperator.GreaterOrEqual: return n => left(n) >= constant;
                case PluralOperator.Equal: return n => left(n) == constant;
                default: return n => left(n) != constant;
            }
        }

        var a = Value(node.First);
        var b = Value(node.Second);
        switch (node.Operator)
        {
            case PluralOperator.Less: return n => a(n) < b(n);
            case PluralOperator.Greater: return n => a(n) > b(n);
            case PluralOperator.LessOrEqual: return n => a(n) <= b(n);
            case PluralOperator.GreaterOrEqual: return n => a(n) >= b(n);
            case PluralOperator.Equal: return n => a(n) == b(n);
            default: return n => a(n) != b(n);
        }
    }

    private static ulong Divide(ulong dividend, ulong divisor) => divisor == 0UL ? 0UL : dividend / divisor;

    private static ulong Remainder(ulong dividend, ulong divisor) => divisor == 0UL ? 0UL : dividend % divisor;
}
