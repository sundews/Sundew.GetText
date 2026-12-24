// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SetterSlotKey.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Runtime.CompilerServices;

/// <summary>
/// The key of a Setter slot of <c>SetterRedirects</c>: the original property and the translation, without the Converter and
/// ConverterParameter.
/// </summary>
/// <remarks>
/// A slot is never removed, so the key holds only the property and texts. A converter can be a new instance on every page or control that
/// declares it in its own resources; in the key, each instance would register a slot and stay alive for good. A styled element gets the
/// converter from the Setter's value instead, and a derived style's Setter with another converter uses the same slot, so it replaces the
/// base style's one, as a Setter of the same property does.
/// </remarks>
internal readonly struct SetterSlotKey : IEquatable<SetterSlotKey>
{
    private readonly object property;
    private readonly string domain;
    private readonly string? context;
    private readonly string text;
    private readonly string? pluralText;
    private readonly string? countName;
    private readonly string? nullText;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetterSlotKey"/> struct.
    /// </summary>
    /// <param name="property">The original property, compared by reference.</param>
    /// <param name="request">The translation.</param>
    public SetterSlotKey(object property, LocalizationRequest request)
    {
        this.property = property;
        this.domain = request.Domain;
        this.context = request.Context;
        this.text = request.Text;
        this.pluralText = request.PluralText;
        this.countName = request.CountName;
        this.nullText = request.NullText;
    }

    /// <summary>
    /// Determines whether two keys name the same slot.
    /// </summary>
    /// <param name="other">The other key.</param>
    /// <returns><see langword="true"/> when they name the same slot.</returns>
    public bool Equals(SetterSlotKey other)
    {
        return ReferenceEquals(this.property, other.property)
            && string.Equals(this.domain, other.domain, StringComparison.Ordinal)
            && string.Equals(this.context, other.context, StringComparison.Ordinal)
            && string.Equals(this.text, other.text, StringComparison.Ordinal)
            && string.Equals(this.pluralText, other.pluralText, StringComparison.Ordinal)
            && string.Equals(this.countName, other.countName, StringComparison.Ordinal)
            && string.Equals(this.nullText, other.nullText, StringComparison.Ordinal);
    }

    /// <summary>
    /// Determines whether an object is a key that names the same slot.
    /// </summary>
    /// <param name="obj">The object.</param>
    /// <returns><see langword="true"/> when it is such a key.</returns>
    public override bool Equals(object? obj)
    {
        return obj is SetterSlotKey other && this.Equals(other);
    }

    /// <summary>
    /// Gets the hash code.
    /// </summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(RuntimeHelpers.GetHashCode(this.property), this.domain, this.context, this.text, this.pluralText, this.countName, this.nullText);
    }
}
