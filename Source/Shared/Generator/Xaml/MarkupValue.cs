// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MarkupValue.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Xaml;

using System;

/// <summary>
/// A value in a markup extension or an attribute: a nested markup extension (as text), or a literal as the XAML parser passes it on.
/// </summary>
internal sealed class MarkupValue
{
    private MarkupValue(string text, bool isExtension)
    {
        this.Text = text;
        this.IsExtension = isExtension;
    }

    /// <summary>
    /// Gets the text: the markup extension as written when <see cref="IsExtension"/>, else the literal without its escapes and without a
    /// leading <c>{}</c>, which WPF and Avalonia strip from quoted and unquoted values alike.
    /// </summary>
    public string Text { get; }

    /// <summary>
    /// Gets a value indicating whether the value is a markup extension.
    /// </summary>
    public bool IsExtension { get; }

    /// <summary>
    /// Creates a markup extension value.
    /// </summary>
    /// <param name="text">The markup extension as written.</param>
    /// <returns>The value.</returns>
    public static MarkupValue Extension(string text)
    {
        return new MarkupValue(text.Trim(), true);
    }

    /// <summary>
    /// Creates a literal value.
    /// </summary>
    /// <param name="text">The literal without its escapes.</param>
    /// <returns>The value.</returns>
    public static MarkupValue Literal(string text)
    {
        return new MarkupValue(text.StartsWith("{}", StringComparison.Ordinal) ? text.Substring(2) : text, false);
    }

    /// <summary>
    /// Reads an attribute value: a markup extension when it starts with <c>{</c> and not with <c>{}</c>.
    /// </summary>
    /// <param name="value">The attribute value.</param>
    /// <returns>The value.</returns>
    public static MarkupValue FromAttribute(string value)
    {
        return MarkupExtensionSyntax.IsMarkupExtension(value) ? Extension(value) : Literal(value);
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return this.Text;
    }
}
