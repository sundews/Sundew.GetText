// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Card.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Infrastructure;

using global::Avalonia;
using global::Avalonia.Controls.Primitives;

/// <summary>
/// A templated control whose control theme localizes its parts.
/// </summary>
public sealed class Card : TemplatedControl
{
    /// <summary>
    /// The number of files.
    /// </summary>
    public static readonly StyledProperty<int> FileCountProperty = AvaloniaProperty.Register<Card, int>(nameof(FileCount));

    /// <summary>
    /// Gets or sets the number of files.
    /// </summary>
    public int FileCount
    {
        get => this.GetValue(FileCountProperty);
        set => this.SetValue(FileCountProperty, value);
    }
}
