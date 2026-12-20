// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TokenDefinition.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural.Ast;

using System;

/// <summary>
/// A token definition that describes behavior of token with specified type.
/// </summary>
public sealed class TokenDefinition
{
    /// <summary>
    /// Gets the null denotation of a token, which is the token for a prefix or literal position.
    /// </summary>
    /// <param name="self">The token to get the denotation for.</param>
    /// <returns>The null denotation token.</returns>
    public delegate Token NullDenotationGetterDelegate(Token self);

    /// <summary>
    /// Gets the left denotation of a token, which is the token for an infix position with the given left operand.
    /// </summary>
    /// <param name="self">The token to get the denotation for.</param>
    /// <param name="left">The token to the left.</param>
    /// <returns>The left denotation token.</returns>
    public delegate Token LeftDenotationGetterDelegate(Token self, Token left);

    /// <summary>
    /// Gets type of the token this definition associated with.
    /// </summary>
    public TokenType TokenType { get; private set; }

    /// <summary>
    /// Gets or sets a left binding power.
    /// </summary>
    public int LeftBindingPower { get; set; }

    private NullDenotationGetterDelegate? nullDenotationGetter;
    private LeftDenotationGetterDelegate? leftDenotationGetter;

    /// <summary>
    /// Initializes a new instance of the <see cref="TokenDefinition"/> class for given token type with given left binding power.
    /// </summary>
    /// <param name="tokenType">The type of the token.</param>
    /// <param name="leftBindingPower">The left binding power.</param>
    public TokenDefinition(TokenType tokenType, int leftBindingPower)
    {
        this.TokenType = tokenType;
        this.LeftBindingPower = leftBindingPower;
    }

    /// <summary>
    /// Sets a null denotation getter.
    /// </summary>
    /// <param name="nullDenotationGetter">The null denotation getter.</param>
    /// <returns>This token definition.</returns>
    public TokenDefinition SetNullDenotationGetter(NullDenotationGetterDelegate? nullDenotationGetter)
    {
        this.nullDenotationGetter = nullDenotationGetter;
        return this;
    }

    /// <summary>
    /// Sets a left denotation getter.
    /// </summary>
    /// <param name="leftDenotationGetter">The left denotation getter.</param>
    /// <returns>This token definition.</returns>
    public TokenDefinition SetLeftDenotationGetter(LeftDenotationGetterDelegate? leftDenotationGetter)
    {
        this.leftDenotationGetter = leftDenotationGetter;
        return this;
    }

    /// <summary>
    /// Gets a null denotation token for given token using the null denotation getter.
    /// </summary>
    /// <param name="self">The token to get the denotation for.</param>
    /// <returns>The null denotation token.</returns>
    public Token GetNullDenotation(Token self)
    {
        if (self == null)
        {
            throw new ArgumentNullException(nameof(self));
        }

        if (this.nullDenotationGetter == null)
        {
            throw new InvalidOperationException("Unable to invoke null denotation getter: getter is not set.");
        }

        if (self.Type != this.TokenType)
        {
            throw new ArgumentException("Unable to invoke null denotation getter: invalid self type.", nameof(self));
        }

        return this.nullDenotationGetter(self);
    }

    /// <summary>
    /// Gets a left denotation token for given token using the left denotation getter.
    /// </summary>
    /// <param name="self">The token to get the denotation for.</param>
    /// <param name="left">The token to the left.</param>
    /// <returns>The left denotation token.</returns>
    public Token GetLeftDenotation(Token self, Token left)
    {
        if (self == null)
        {
            throw new ArgumentNullException(nameof(self));
        }

        if (this.leftDenotationGetter == null)
        {
            throw new InvalidOperationException("Unable to invoke left denotation getter: getter is not set.");
        }

        if (self.Type != this.TokenType)
        {
            throw new ArgumentException("Unable to invoke null denotation getter: invalid self type.", nameof(self));
        }

        return this.leftDenotationGetter(self, left);
    }
}
