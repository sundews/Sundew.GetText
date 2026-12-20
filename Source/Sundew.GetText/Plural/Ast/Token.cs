// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Token.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural.Ast;

/// <summary>
/// Represents a node in the abstract syntax tree.
/// </summary>
public sealed class Token
{
    /// <summary>
    /// The maximum number of children a token can have.
    /// </summary>
    public const int MAXCHILDCOUNT = 3;

    /// <summary>
    /// Initializes a new instance of the <see cref="Token"/> class with given type and (optional) value.
    /// </summary>
    /// <param name="type">The token type.</param>
    /// <param name="value">The token value.</param>
    public Token(TokenType type, long value = 0)
    {
        this.Type = type;
        this.Value = value;
    }

    /// <summary>
    /// Gets the type of the current token.
    /// </summary>
    public TokenType Type { get; private set; }

    /// <summary>
    /// Gets or sets an optional value associated with this token.
    /// </summary>
    public long Value { get; set; }

    /// <summary>
    /// Gets token children.
    /// </summary>
    public Token[] Children { get; } = new Token[MAXCHILDCOUNT];
}
