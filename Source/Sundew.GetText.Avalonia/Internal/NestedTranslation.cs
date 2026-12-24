// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NestedTranslation.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;

/// <summary>
/// What a binding shows that was provided for a translation inside another one. An outer translation that cannot bind it, such as one that
/// is the Source of a Binding, shows this live text instead.
/// </summary>
internal sealed class NestedTranslation
{
    private readonly Func<ILocalized> createLiveText;

    /// <summary>
    /// Initializes a new instance of the <see cref="NestedTranslation"/> class.
    /// </summary>
    /// <param name="hasBoundValues">Whether the translation, or one nested in it, has a bound value.</param>
    /// <param name="createLiveText">Creates the live text of the translation, with its constants and without its bound values.</param>
    public NestedTranslation(bool hasBoundValues, Func<ILocalized> createLiveText)
    {
        this.HasBoundValues = hasBoundValues;
        this.createLiveText = createLiveText;
    }

    /// <summary>
    /// Gets a value indicating whether the translation, or one nested in it, has a bound value.
    /// </summary>
    public bool HasBoundValues { get; }

    /// <summary>
    /// Creates the live text of the translation, with its constants and without its bound values.
    /// </summary>
    /// <returns>The live text.</returns>
    public ILocalized CreateLiveText()
    {
        return this.createLiveText();
    }
}
