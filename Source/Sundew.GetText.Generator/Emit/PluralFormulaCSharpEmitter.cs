// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralFormulaCSharpEmitter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Emit;

using System.Globalization;
using System.Text;
using Sundew.GetText.Plural.Formulas;

/// <summary>
/// Prints a plural formula as a C# expression with C semantics on <see langword="ulong"/>, matching the core's closure compiler:
/// comparisons and <c>&amp;&amp;</c>, <c>||</c>, <c>!</c> yield <c>1UL</c>/<c>0UL</c>, <c>?:</c> tests <c>!= 0UL</c>, and division or remainder by zero yields <c>0UL</c>.
/// </summary>
internal static class PluralFormulaCSharpEmitter
{
    /// <summary>The name of the generated division helper, used when the divisor is not a constant.</summary>
    public const string DivideName = "Divide";

    /// <summary>The name of the generated remainder helper, used when the divisor is not a constant.</summary>
    public const string RemainderName = "Remainder";

    /// <summary>
    /// Emits the formula as an expression of type <see langword="ulong"/> over a <see langword="ulong"/> variable <c>n</c>.
    /// </summary>
    /// <param name="node">The parsed formula.</param>
    /// <returns>The expression.</returns>
    public static string Emit(PluralNode node)
    {
        var builder = new StringBuilder();
        Value(builder, node);
        return builder.ToString();
    }

    private static void Value(StringBuilder builder, PluralNode node)
    {
        switch (node.Operator)
        {
            case PluralOperator.N:
                builder.Append('n');
                return;
            case PluralOperator.Number:
                builder.Append(node.Value.ToString(CultureInfo.InvariantCulture)).Append("UL");
                return;
            case PluralOperator.Conditional:
                builder.Append('(');
                Bool(builder, node.First);
                builder.Append(" ? ");
                Value(builder, node.Second);
                builder.Append(" : ");
                Value(builder, node.Third);
                builder.Append(')');
                return;
            case PluralOperator.Add:
            case PluralOperator.Subtract:
            case PluralOperator.Multiply:
                Binary(builder, node);
                return;
            case PluralOperator.Divide:
            case PluralOperator.Modulo:
                Division(builder, node);
                return;
            default:
                builder.Append('(');
                Bool(builder, node);
                builder.Append(" ? 1UL : 0UL)");
                return;
        }
    }

    private static void Bool(StringBuilder builder, PluralNode node)
    {
        switch (node.Operator)
        {
            case PluralOperator.And:
            case PluralOperator.Or:
                builder.Append('(');
                Bool(builder, node.First);
                builder.Append(' ').Append(PluralFormulaText.GetSymbol(node.Operator)).Append(' ');
                Bool(builder, node.Second);
                builder.Append(')');
                return;
            case PluralOperator.Not:
                builder.Append('!');
                Bool(builder, node.First);
                return;
            case PluralOperator.Less:
            case PluralOperator.Greater:
            case PluralOperator.LessOrEqual:
            case PluralOperator.GreaterOrEqual:
            case PluralOperator.Equal:
            case PluralOperator.NotEqual:
                Binary(builder, node);
                return;
            default:
                builder.Append('(');
                Value(builder, node);
                builder.Append(" != 0UL)");
                return;
        }
    }

    private static void Binary(StringBuilder builder, PluralNode node)
    {
        builder.Append('(');
        Value(builder, node.First);
        builder.Append(' ').Append(PluralFormulaText.GetSymbol(node.Operator)).Append(' ');
        Value(builder, node.Second);
        builder.Append(')');
    }

    private static void Division(StringBuilder builder, PluralNode node)
    {
        if (node.Second.Operator == PluralOperator.Number)
        {
            if (node.Second.Value == 0UL)
            {
                builder.Append("0UL");
                return;
            }

            Binary(builder, node);
            return;
        }

        builder.Append(node.Operator == PluralOperator.Divide ? DivideName : RemainderName).Append('(');
        Value(builder, node.First);
        builder.Append(", ");
        Value(builder, node.Second);
        builder.Append(')');
    }
}
