// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ArgExtension.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using Avalonia.Markup.Xaml;

/// <summary>
/// {sgt:Arg}: an argument with a name of its own, for a value whose binding path does not end in the name of its hole, as in
/// <c>{sgt:Localize '{}{Who} signed in', {sgt:Arg Who, {Binding}}}</c>.
/// </summary>
public sealed class ArgExtension : MarkupExtension
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ArgExtension"/> class.
    /// </summary>
    public ArgExtension()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ArgExtension"/> class.
    /// </summary>
    /// <param name="placeholder">The name of the placeholder the argument fills, such as <c>Who</c> for <c>{Who}</c>.</param>
    /// <param name="value">The value: a binding or a constant.</param>
    public ArgExtension(string placeholder, object? value)
    {
        this.Placeholder = placeholder;
        this.Value = value;
    }

    /// <summary>
    /// Gets or sets the name of the placeholder the argument fills, such as <c>Who</c> for <c>{Who}</c>.
    /// </summary>
    public string? Placeholder { get; set; }

    /// <summary>
    /// Gets or sets the value: a binding or a constant.
    /// </summary>
    public object? Value { get; set; }

    /// <inheritdoc/>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        // The extension reads the name and the value from this object. Avalonia gives an extension in a positional argument the target of the
        // outer extension (the element and its property), so the target cannot tell an argument from a misplaced {sgt:Arg}.
        return this;
    }
}
