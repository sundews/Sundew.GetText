// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralNode.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural.Formulas;

/// <summary>
/// An immutable node of a parsed plural formula.
/// </summary>
/// <remarks>
/// Shared with Sundew.GetText.Generator (netstandard2.0): string APIs only.
/// </remarks>
internal sealed class PluralNode
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PluralNode"/> class.
    /// </summary>
    /// <param name="operator">The operator.</param>
    /// <param name="value">The value of a <see cref="PluralOperator.Number"/>.</param>
    /// <param name="a">The first operand: the only one of <see cref="PluralOperator.Not"/>, the condition of <see cref="PluralOperator.Conditional"/>.</param>
    /// <param name="b">The second operand: the value when the condition is true for <see cref="PluralOperator.Conditional"/>.</param>
    /// <param name="c">The value when the condition is false for <see cref="PluralOperator.Conditional"/>.</param>
    public PluralNode(PluralOperator @operator, ulong value = 0, PluralNode? a = null, PluralNode? b = null, PluralNode? c = null)
    {
        this.Operator = @operator;
        this.Value = value;
        this.A = a;
        this.B = b;
        this.C = c;
        this.Depth = 1 + Max(a?.Depth ?? 0, Max(b?.Depth ?? 0, c?.Depth ?? 0));
    }

    /// <summary>
    /// Gets the operator.
    /// </summary>
    public PluralOperator Operator { get; }

    /// <summary>
    /// Gets the value of a <see cref="PluralOperator.Number"/>.
    /// </summary>
    public ulong Value { get; }

    /// <summary>
    /// Gets the first operand.
    /// </summary>
    public PluralNode? A { get; }

    /// <summary>
    /// Gets the second operand.
    /// </summary>
    public PluralNode? B { get; }

    /// <summary>
    /// Gets the third operand (the value when the condition is false of a conditional).
    /// </summary>
    public PluralNode? C { get; }

    /// <summary>
    /// Gets the height of the tree below and including this node; the parser limits it so that recursive code over the tree cannot overflow the stack.
    /// </summary>
    public int Depth { get; }

    /// <summary>
    /// Gets a value indicating whether the node yields a C truth value (0 or 1): comparisons, <c>&amp;&amp;</c>, <c>||</c> and <c>!</c>.
    /// </summary>
    public bool IsBoolean => (this.Operator >= PluralOperator.Less && this.Operator <= PluralOperator.Or) || this.Operator == PluralOperator.Not;

    /// <summary>
    /// Gets the first operand, which an operator other than a leaf always has.
    /// </summary>
    internal PluralNode First => this.A!;

    /// <summary>
    /// Gets the second operand, which a binary operator and a conditional always have.
    /// </summary>
    internal PluralNode Second => this.B!;

    /// <summary>
    /// Gets the third operand, which a conditional always has.
    /// </summary>
    internal PluralNode Third => this.C!;

    private static int Max(int x, int y) => x > y ? x : y;
}
