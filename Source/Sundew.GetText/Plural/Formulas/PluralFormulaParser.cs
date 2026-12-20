// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralFormulaParser.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural.Formulas;

using System;
using System.Globalization;

/// <summary>
/// Parses a gettext plural formula with the grammar and precedence of GNU gettext's <c>plural.y</c>, which is C's.
/// </summary>
/// <remarks>
/// <para>Precedence, lowest first: <c>?:</c> (right associative), <c>||</c>, <c>&amp;&amp;</c>, <c>== !=</c>, <c>&lt; &gt; &lt;= &gt;=</c>,
/// <c>+ -</c>, <c>* / %</c>, <c>!</c> (right associative), then <c>n</c>, numbers and parentheses.</para>
/// <para>Numbers are unsigned 64-bit, as gettext's <c>unsigned long int</c>. A trailing <c>;</c> is accepted.</para>
/// <para>Shared with Sundew.GetText.Generator (netstandard2.0): string APIs only.</para>
/// </remarks>
internal sealed class PluralFormulaParser
{
    /// <summary>
    /// The deepest tree and the deepest nesting the parser accepts, so that recursion over the tree cannot overflow the stack.
    /// The standard formulas are less than 20 deep.
    /// </summary>
    internal const int MaxDepth = 256;

    private static readonly string[][] BinaryLevels =
    {
        new[] { "||" },
        new[] { "&&" },
        new[] { "==", "!=" },
        new[] { "<=", ">=", "<", ">" },
        new[] { "+", "-" },
        new[] { "*", "/", "%" },
    };

    private readonly string text;
    private int position;
    private int nesting;

    private PluralFormulaParser(string text)
    {
        this.text = text;
    }

    /// <summary>
    /// Parses a plural formula such as <c>n%10==1 &amp;&amp; n%100!=11 ? 0 : 1</c>.
    /// </summary>
    /// <param name="formula">The formula, the text after <c>plural=</c>.</param>
    /// <returns>The root of the parsed formula.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="formula"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">The formula is not a valid plural formula, a number does not fit 64 bits, or it nests deeper than <see cref="MaxDepth"/>.</exception>
    public static PluralNode Parse(string formula)
    {
        if (formula == null)
        {
            throw new ArgumentNullException(nameof(formula));
        }

        var parser = new PluralFormulaParser(formula);
        var root = parser.ParseConditional();
        parser.SkipWhitespace();
        if (parser.position < formula.Length && formula[parser.position] == ';')
        {
            parser.position++;
            parser.SkipWhitespace();
        }

        if (parser.position != formula.Length)
        {
            throw parser.Error("Unexpected '" + formula[parser.position] + "'");
        }

        return root;
    }

    private static PluralOperator GetOperator(string token)
    {
        switch (token)
        {
            case "||": return PluralOperator.Or;
            case "&&": return PluralOperator.And;
            case "==": return PluralOperator.Equal;
            case "!=": return PluralOperator.NotEqual;
            case "<=": return PluralOperator.LessOrEqual;
            case ">=": return PluralOperator.GreaterOrEqual;
            case "<": return PluralOperator.Less;
            case ">": return PluralOperator.Greater;
            case "+": return PluralOperator.Add;
            case "-": return PluralOperator.Subtract;
            case "*": return PluralOperator.Multiply;
            case "/": return PluralOperator.Divide;
            default: return PluralOperator.Modulo;
        }
    }

    private PluralNode ParseConditional()
    {
        this.Enter();
        var condition = this.ParseBinary(0);
        PluralNode result = condition;
        if (this.Accept("?"))
        {
            var whenTrue = this.ParseConditional();
            this.Expect(":");
            var whenFalse = this.ParseConditional();
            result = this.Create(PluralOperator.Conditional, 0, condition, whenTrue, whenFalse);
        }

        this.nesting--;
        return result;
    }

    private PluralNode ParseBinary(int level)
    {
        if (level == BinaryLevels.Length)
        {
            return this.ParseUnary();
        }

        var left = this.ParseBinary(level + 1);
        while (true)
        {
            string? matched = null;
            foreach (var token in BinaryLevels[level])
            {
                if (this.Accept(token))
                {
                    matched = token;
                    break;
                }
            }

            if (matched == null)
            {
                return left;
            }

            var right = this.ParseBinary(level + 1);
            left = this.Create(GetOperator(matched), 0, left, right);
        }
    }

    private PluralNode ParseUnary()
    {
        if (this.Accept("!"))
        {
            this.Enter();
            var operand = this.ParseUnary();
            this.nesting--;
            return this.Create(PluralOperator.Not, 0, operand);
        }

        this.SkipWhitespace();
        if (this.position >= this.text.Length)
        {
            throw this.Error("Unexpected end of formula");
        }

        char character = this.text[this.position];
        if (character == 'n')
        {
            this.position++;
            return new PluralNode(PluralOperator.N);
        }

        if (character >= '0' && character <= '9')
        {
            ulong value = 0;
            while (this.position < this.text.Length && this.text[this.position] >= '0' && this.text[this.position] <= '9')
            {
                ulong digit = (ulong)(this.text[this.position] - '0');
                if (value > (ulong.MaxValue - digit) / 10)
                {
                    throw this.Error("The number does not fit 64 bits");
                }

                value = (value * 10) + digit;
                this.position++;
            }

            return new PluralNode(PluralOperator.Number, value);
        }

        if (character == '(')
        {
            this.position++;
            var inner = this.ParseConditional();
            this.Expect(")");
            return inner;
        }

        throw this.Error("Unexpected '" + character + "'");
    }

    private PluralNode Create(PluralOperator @operator, ulong value, PluralNode a, PluralNode? b = null, PluralNode? c = null)
    {
        var node = new PluralNode(@operator, value, a, b, c);
        if (node.Depth > MaxDepth)
        {
            throw this.Error("The formula is nested deeper than " + MaxDepth.ToString(CultureInfo.InvariantCulture));
        }

        return node;
    }

    private void Enter()
    {
        if (++this.nesting > MaxDepth)
        {
            throw this.Error("The formula is nested deeper than " + MaxDepth.ToString(CultureInfo.InvariantCulture));
        }
    }

    private void SkipWhitespace()
    {
        while (this.position < this.text.Length && IsWhitespace(this.text[this.position]))
        {
            this.position++;
        }

        static bool IsWhitespace(char character) => character == ' ' || character == '\t' || character == '\r' || character == '\n';
    }

    private bool Accept(string token)
    {
        this.SkipWhitespace();
        if (string.CompareOrdinal(this.text, this.position, token, 0, token.Length) != 0)
        {
            return false;
        }

        // A one character token must not be the start of a two character one: "<" of "<=", "!" of "!=".
        if (token.Length == 1 && (token == "<" || token == ">" || token == "!") && this.position + 1 < this.text.Length && this.text[this.position + 1] == '=')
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
            throw this.Error(this.position < this.text.Length ? "Expected '" + token + "' but found '" + this.text[this.position] + "'" : "Expected '" + token + "' but the formula ended");
        }
    }

    private FormatException Error(string message)
    {
        return new FormatException(message + " at position " + this.position.ToString(CultureInfo.InvariantCulture) + " of the plural formula \"" + this.text + "\".");
    }
}
