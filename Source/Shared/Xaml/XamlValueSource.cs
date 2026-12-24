// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlValueSource.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;

/// <summary>
/// Where one value of a translation comes from: a child of the MultiBinding, or a constant.
/// </summary>
internal sealed class XamlValueSource
{
    private readonly int child;
    private readonly object? constant;

    private XamlValueSource(int child, object? constant)
    {
        this.child = child;
        this.constant = constant;
    }

    /// <summary>
    /// Creates the source of a value bound by a child of the MultiBinding.
    /// </summary>
    /// <param name="child">The index of the child in the converter's values.</param>
    /// <returns>The source.</returns>
    public static XamlValueSource Child(int child)
    {
        return new XamlValueSource(child, null);
    }

    /// <summary>
    /// Creates the source of a constant.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The source.</returns>
    public static XamlValueSource Constant(object? value)
    {
        return new XamlValueSource(-1, value);
    }

    /// <summary>
    /// Gets a value indicating whether the value may be a live text (<see cref="ILocalized"/>): a child of the MultiBinding, or a constant
    /// live text.
    /// </summary>
    public bool MayBeLive => this.child >= 0 || this.constant is ILocalized;

    /// <summary>
    /// Reads the value.
    /// </summary>
    /// <param name="readChild">Reads a child of the MultiBinding by its index in the converter's values.</param>
    /// <returns>The value.</returns>
    public object? Read(Func<int, object?> readChild)
    {
        return this.child < 0 ? this.constant : readChild(this.child);
    }

    /// <summary>
    /// Determines whether the value is set: a constant always is, a child of the MultiBinding when it is resolved.
    /// </summary>
    /// <param name="isChildSet">Determines whether a child of the MultiBinding is resolved, by its index in the converter's values.</param>
    /// <returns><see langword="true"/> when the value is set.</returns>
    public bool IsSet(Func<int, bool> isChildSet)
    {
        return this.child < 0 || isChildSet(this.child);
    }
}
