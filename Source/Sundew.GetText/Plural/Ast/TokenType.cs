// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TokenType.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural.Ast;

/// <summary>
/// The types of the tokens in a plural formula.
/// </summary>
public enum TokenType : int
{
    /// <summary>
    /// No token.
    /// </summary>
    None,

    /// <summary>
    /// The ternary if operator (<c>?</c>).
    /// </summary>
    TernaryIf,

    /// <summary>
    /// The ternary else operator (<c>:</c>).
    /// </summary>
    TernaryElse,

    /// <summary>
    /// The logical or operator (<c>||</c>).
    /// </summary>
    Or,

    /// <summary>
    /// The logical and operator (<c>&amp;&amp;</c>).
    /// </summary>
    And,

    /// <summary>
    /// The equality operator (<c>==</c>).
    /// </summary>
    Equals,

    /// <summary>
    /// The inequality operator (<c>!=</c>).
    /// </summary>
    NotEquals,

    /// <summary>
    /// The greater than operator (<c>&gt;</c>).
    /// </summary>
    GreaterThan,

    /// <summary>
    /// The less than operator (<c>&lt;</c>).
    /// </summary>
    LessThan,

    /// <summary>
    /// The greater than or equal operator (<c>&gt;=</c>).
    /// </summary>
    GreaterOrEquals,

    /// <summary>
    /// The less than or equal operator (<c>&lt;=</c>).
    /// </summary>
    LessOrEquals,

    /// <summary>
    /// The subtraction operator (<c>-</c>).
    /// </summary>
    Minus,

    /// <summary>
    /// The addition operator (<c>+</c>).
    /// </summary>
    Plus,

    /// <summary>
    /// The multiplication operator (<c>*</c>).
    /// </summary>
    Multiply,

    /// <summary>
    /// The division operator (<c>/</c>).
    /// </summary>
    Divide,

    /// <summary>
    /// The remainder operator (<c>%</c>).
    /// </summary>
    Modulo,

    /// <summary>
    /// The logical not operator (<c>!</c>).
    /// </summary>
    Not,

    /// <summary>
    /// The variable <c>n</c>, the number to find the plural form for.
    /// </summary>
    N,

    /// <summary>
    /// A number literal.
    /// </summary>
    Number,

    /// <summary>
    /// A left parenthesis (<c>(</c>).
    /// </summary>
    LeftParenthesis,

    /// <summary>
    /// A right parenthesis (<c>)</c>).
    /// </summary>
    RightParenthesis,

    /// <summary>
    /// The end of the formula.
    /// </summary>
    EOF,
}
