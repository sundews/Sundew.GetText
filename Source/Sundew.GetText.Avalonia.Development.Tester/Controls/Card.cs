// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Card.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester.Controls;

using global::Avalonia;
using global::Avalonia.Controls;

/// <summary>
/// The app's own control with a styled property set by {sgt:Localize} (A5).
/// </summary>
public class Card : Control
{
    public static readonly StyledProperty<string?> TitleProperty = AvaloniaProperty.Register<Card, string?>(nameof(Title));

    public string? Title
    {
        get => this.GetValue(TitleProperty);
        set => this.SetValue(TitleProperty, value);
    }
}
