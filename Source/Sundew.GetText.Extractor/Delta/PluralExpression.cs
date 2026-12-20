// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralExpression.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Delta;

using System;
using System.Globalization;

/// <summary>
/// The <c>plural=</c> expression of a <c>Plural-Forms</c> header (C syntax: <c>n</c>, integers, <c>! * / % + - &lt; &lt;= &gt; &gt;= == !=
/// &amp;&amp; || ?:</c> and parentheses), evaluated the way <c>msgfmt -c</c> does to decide which plural forms must hold every placeholder:
/// a form used for more than four values of n in 0 to 1000 must, a form used for at most four (msgstr[0] of <c>n != 1</c>) need not.
/// </summary>
internal sealed class PluralExpression
{
    private const int LastValue = 1000;
    private const int RareUses = 4;
    private readonly string text;
    private int position;

    private PluralExpression(string text)
    {
        this.text = text;
    }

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
        var expression = GetExpression(pluralForms);
        var uses = new int[pluralCount];
        if (expression != null)
        {
            try
            {
                for (var n = 0L; n <= LastValue; n++)
                {
                    var form = new PluralExpression(expression).Evaluate(n);
                    if (form < 0 || form >= pluralCount)
                    {
                        expression = null;
                        break;
                    }

                    uses[form]++;
                }
            }
            catch (Exception exception) when (exception is FormatException or DivideByZeroException)
            {
                expression = null;
            }
        }

        for (var form = 0; form < pluralCount; form++)
        {
            strict[form] = expression is null || uses[form] > RareUses;
        }

        return strict;
    }

    /// <summary>
    /// Evaluates the expression for a number.
    /// </summary>
    /// <param name="n">The number.</param>
    /// <returns>The plural form.</returns>
    /// <exception cref="FormatException">The expression is malformed.</exception>
    public long Evaluate(long n)
    {
        this.position = 0;
        var value = this.Conditional(n);
        this.SkipSpaces();
        if (this.position != this.text.Length)
        {
            throw new FormatException("Unexpected text in the plural expression.");
        }

        return value;
    }

    private static string? GetExpression(string? pluralForms)
    {
        if (pluralForms is null)
        {
            return null;
        }

        var start = pluralForms.IndexOf("plural", StringComparison.Ordinal);
        while (start >= 0)
        {
            var index = start + "plural".Length;
            while (index < pluralForms.Length && pluralForms[index] == ' ')
            {
                index++;
            }

            if (index < pluralForms.Length && pluralForms[index] == '=')
            {
                var end = pluralForms.IndexOf(';', index + 1);
                return (end < 0 ? pluralForms.Substring(index + 1) : pluralForms.Substring(index + 1, end - index - 1)).Trim();
            }

            start = pluralForms.IndexOf("plural", index, StringComparison.Ordinal);
        }

        return null;
    }

    private static long ToLong(bool value)
    {
        return value ? 1 : 0;
    }

    private long Conditional(long n)
    {
        var condition = this.Or(n);
        if (!this.Accept("?"))
        {
            return condition;
        }

        var whenTrue = this.Conditional(n);
        this.Expect(":");
        var whenFalse = this.Conditional(n);
        return condition != 0 ? whenTrue : whenFalse;
    }

    private long Or(long n)
    {
        var value = this.And(n);
        while (this.Accept("||"))
        {
            var right = this.And(n);
            value = ToLong(value != 0 || right != 0);
        }

        return value;
    }

    private long And(long n)
    {
        var value = this.Equality(n);
        while (this.Accept("&&"))
        {
            var right = this.Equality(n);
            value = ToLong(value != 0 && right != 0);
        }

        return value;
    }

    private long Equality(long n)
    {
        var value = this.Relation(n);
        while (true)
        {
            if (this.Accept("=="))
            {
                value = ToLong(value == this.Relation(n));
            }
            else if (this.Accept("!="))
            {
                value = ToLong(value != this.Relation(n));
            }
            else
            {
                return value;
            }
        }
    }

    private long Relation(long n)
    {
        var value = this.Additive(n);
        while (true)
        {
            if (this.Accept("<="))
            {
                value = ToLong(value <= this.Additive(n));
            }
            else if (this.Accept(">="))
            {
                value = ToLong(value >= this.Additive(n));
            }
            else if (this.Accept("<"))
            {
                value = ToLong(value < this.Additive(n));
            }
            else if (this.Accept(">"))
            {
                value = ToLong(value > this.Additive(n));
            }
            else
            {
                return value;
            }
        }
    }

    private long Additive(long n)
    {
        var value = this.Multiplicative(n);
        while (true)
        {
            if (this.Accept("+"))
            {
                value += this.Multiplicative(n);
            }
            else if (this.Accept("-"))
            {
                value -= this.Multiplicative(n);
            }
            else
            {
                return value;
            }
        }
    }

    private long Multiplicative(long n)
    {
        var value = this.Unary(n);
        while (true)
        {
            if (this.Accept("*"))
            {
                value *= this.Unary(n);
            }
            else if (this.Accept("/"))
            {
                value /= this.Unary(n);
            }
            else if (this.Accept("%"))
            {
                value %= this.Unary(n);
            }
            else
            {
                return value;
            }
        }
    }

    private long Unary(long n)
    {
        if (this.Accept("!"))
        {
            return ToLong(this.Unary(n) == 0);
        }

        if (this.Accept("-"))
        {
            return -this.Unary(n);
        }

        return this.Primary(n);
    }

    private long Primary(long n)
    {
        this.SkipSpaces();
        if (this.Accept("("))
        {
            var value = this.Conditional(n);
            this.Expect(")");
            return value;
        }

        if (this.position < this.text.Length && this.text[this.position] == 'n')
        {
            this.position++;
            return n;
        }

        var start = this.position;
        while (this.position < this.text.Length && char.IsAsciiDigit(this.text[this.position]))
        {
            this.position++;
        }

        if (start == this.position)
        {
            throw new FormatException("A number or n was expected in the plural expression.");
        }

        return long.Parse(this.text.AsSpan(start, this.position - start), NumberStyles.None, CultureInfo.InvariantCulture);
    }

    private bool Accept(string token)
    {
        this.SkipSpaces();
        if (string.CompareOrdinal(this.text, this.position, token, 0, token.Length) != 0)
        {
            return false;
        }

        // "<" and ">" must not take the first character of "<=" and ">=", nor "!" that of "!=".
        if (token.Length == 1 && token[0] is '<' or '>' or '!' && this.position + 1 < this.text.Length && this.text[this.position + 1] == '=')
        {
            return false;
        }

        this.position += token.Length;
        return true;
    }

    private void Expect(string token)
    {
        if (!this.Accept(token))
        {
            throw new FormatException("'" + token + "' was expected in the plural expression.");
        }
    }

    private void SkipSpaces()
    {
        while (this.position < this.text.Length && char.IsWhiteSpace(this.text[this.position]))
        {
            this.position++;
        }
    }
}
