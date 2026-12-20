// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralFormulaText.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural.Formulas;

using System;
using System.Globalization;
using System.Text;

/// <summary>
/// The two text forms of a plural formula that are used as cache and lookup keys: the normalized text and the canonical text.
/// </summary>
/// <remarks>
/// Shared with Sundew.GetText.Generator (netstandard2.0): string APIs only.
/// </remarks>
internal static class PluralFormulaText
{
    /// <summary>
    /// The precedence of <c>?:</c>, the lowest.
    /// </summary>
    internal const int ConditionalPrecedence = 1;

    /// <summary>
    /// The precedence of <c>!</c>.
    /// </summary>
    internal const int NotPrecedence = 8;

    /// <summary>
    /// Normalizes a formula without parsing it: drops whitespace, a trailing <c>;</c> and redundant parentheses around the whole formula.
    /// </summary>
    /// <param name="formula">The formula.</param>
    /// <returns>The normalized formula; the same instance when nothing was dropped.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="formula"/> is <see langword="null"/>.</exception>
    public static string Normalize(string formula)
    {
        if (formula == null)
        {
            throw new ArgumentNullException(nameof(formula));
        }

        char[] buffer = new char[formula.Length];
        int length = 0;
        foreach (char character in formula)
        {
            if (character != ' ' && character != '\t' && character != '\r' && character != '\n')
            {
                buffer[length++] = character;
            }
        }

        if (length > 0 && buffer[length - 1] == ';')
        {
            length--;
        }

        int start = 0;
        int end = length;
        if (length >= 2 && buffer[0] == '(' && buffer[length - 1] == ')')
        {
            int[]? closing = FindClosingParentheses(buffer, length);
            while (closing != null && end - start >= 2 && buffer[start] == '(' && closing[start] == end - 1)
            {
                start++;
                end--;
            }
        }

        return start == 0 && end == formula.Length ? formula : new string(buffer, start, end - start);
    }

    /// <summary>
    /// Prints a parsed formula with the fewest parentheses C precedence needs and no whitespace. The result depends only on the tree,
    /// so formulas that differ only in parentheses and spacing get the same canonical text.
    /// </summary>
    /// <param name="node">The root of the parsed formula.</param>
    /// <returns>The canonical text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="node"/> is <see langword="null"/>.</exception>
    public static string Canonical(PluralNode node)
    {
        if (node == null)
        {
            throw new ArgumentNullException(nameof(node));
        }

        var builder = new StringBuilder(64);
        Print(builder, node);
        return builder.ToString();
    }

    /// <summary>
    /// Gets the C precedence of an operator, from 1 (<c>?:</c>) to 9 (<c>n</c> and numbers).
    /// </summary>
    /// <param name="operator">The operator.</param>
    /// <returns>The precedence; a higher value binds tighter.</returns>
    public static int GetPrecedence(PluralOperator @operator)
    {
        switch (@operator)
        {
            case PluralOperator.Conditional: return ConditionalPrecedence;
            case PluralOperator.Or: return 2;
            case PluralOperator.And: return 3;
            case PluralOperator.Equal:
            case PluralOperator.NotEqual: return 4;
            case PluralOperator.Less:
            case PluralOperator.Greater:
            case PluralOperator.LessOrEqual:
            case PluralOperator.GreaterOrEqual: return 5;
            case PluralOperator.Add:
            case PluralOperator.Subtract: return 6;
            case PluralOperator.Multiply:
            case PluralOperator.Divide:
            case PluralOperator.Modulo: return 7;
            case PluralOperator.Not: return NotPrecedence;
            default: return 9;
        }
    }

    /// <summary>
    /// Gets the C symbol of a binary operator.
    /// </summary>
    /// <param name="operator">The binary operator.</param>
    /// <returns>The symbol, such as <c>&amp;&amp;</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="operator"/> is not a binary operator.</exception>
    public static string GetSymbol(PluralOperator @operator)
    {
        switch (@operator)
        {
            case PluralOperator.Multiply: return "*";
            case PluralOperator.Divide: return "/";
            case PluralOperator.Modulo: return "%";
            case PluralOperator.Add: return "+";
            case PluralOperator.Subtract: return "-";
            case PluralOperator.Less: return "<";
            case PluralOperator.Greater: return ">";
            case PluralOperator.LessOrEqual: return "<=";
            case PluralOperator.GreaterOrEqual: return ">=";
            case PluralOperator.Equal: return "==";
            case PluralOperator.NotEqual: return "!=";
            case PluralOperator.And: return "&&";
            case PluralOperator.Or: return "||";
            default: throw new ArgumentOutOfRangeException(nameof(@operator), @operator, "Not a binary operator.");
        }
    }

    // For every '(' the index of its ')', in one pass; null when the parentheses are unbalanced (the parser reports that).
    private static int[]? FindClosingParentheses(char[] buffer, int length)
    {
        var closing = new int[length];
        var open = new int[length];
        int depth = 0;
        for (int i = 0; i < length; i++)
        {
            if (buffer[i] == '(')
            {
                open[depth++] = i;
            }
            else if (buffer[i] == ')')
            {
                if (depth == 0)
                {
                    return null;
                }

                closing[open[--depth]] = i;
            }
        }

        return depth == 0 ? closing : null;
    }

    private static void Print(StringBuilder builder, PluralNode node)
    {
        switch (node.Operator)
        {
            case PluralOperator.N:
                builder.Append('n');
                return;
            case PluralOperator.Number:
                builder.Append(node.Value.ToString(CultureInfo.InvariantCulture));
                return;
            case PluralOperator.Not:
                builder.Append('!');
                PrintOperand(builder, node.First, GetPrecedence(node.First.Operator) < NotPrecedence);
                return;
            case PluralOperator.Conditional:
                PrintOperand(builder, node.First, GetPrecedence(node.First.Operator) <= ConditionalPrecedence);
                builder.Append('?');
                Print(builder, node.Second);
                builder.Append(':');
                Print(builder, node.Third);
                return;
            default:
                int precedence = GetPrecedence(node.Operator);
                PrintOperand(builder, node.First, GetPrecedence(node.First.Operator) < precedence);
                builder.Append(GetSymbol(node.Operator));
                PrintOperand(builder, node.Second, GetPrecedence(node.Second.Operator) <= precedence);
                return;
        }
    }

    private static void PrintOperand(StringBuilder builder, PluralNode node, bool parenthesize)
    {
        if (parenthesize)
        {
            builder.Append('(');
        }

        Print(builder, node);
        if (parenthesize)
        {
            builder.Append(')');
        }
    }
}
