// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralOperator.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural.Formulas;

/// <summary>
/// The operators of a gettext plural formula, the leaves <c>n</c> and numbers included.
/// </summary>
/// <remarks>
/// Shared with Sundew.GetText.Generator (netstandard2.0): string APIs only.
/// </remarks>
internal enum PluralOperator
{
    /// <summary>The variable <c>n</c>.</summary>
    N,

    /// <summary>An unsigned 64-bit number.</summary>
    Number,

    /// <summary>The logical not, <c>!a</c>.</summary>
    Not,

    /// <summary>The multiplication, <c>a * b</c>.</summary>
    Multiply,

    /// <summary>The division, <c>a / b</c>.</summary>
    Divide,

    /// <summary>The remainder, <c>a % b</c>.</summary>
    Modulo,

    /// <summary>The addition, <c>a + b</c>.</summary>
    Add,

    /// <summary>The subtraction, <c>a - b</c>.</summary>
    Subtract,

    /// <summary>The comparison <c>a &lt; b</c>.</summary>
    Less,

    /// <summary>The comparison <c>a &gt; b</c>.</summary>
    Greater,

    /// <summary>The comparison <c>a &lt;= b</c>.</summary>
    LessOrEqual,

    /// <summary>The comparison <c>a &gt;= b</c>.</summary>
    GreaterOrEqual,

    /// <summary>The comparison <c>a == b</c>.</summary>
    Equal,

    /// <summary>The comparison <c>a != b</c>.</summary>
    NotEqual,

    /// <summary>The logical and, <c>a &amp;&amp; b</c>.</summary>
    And,

    /// <summary>The logical or, <c>a || b</c>.</summary>
    Or,

    /// <summary>The conditional, <c>a ? b : c</c>.</summary>
    Conditional,
}
