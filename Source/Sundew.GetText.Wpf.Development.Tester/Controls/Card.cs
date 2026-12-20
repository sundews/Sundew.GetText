// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Card.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Development.Tester.Controls;

using System.Windows;
using System.Windows.Controls;

/// <summary>
/// The app's own control with a dependency property set by {sgt:Localize} (A5).
/// </summary>
public class Card : Control
{
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(string), typeof(Card), new PropertyMetadata(string.Empty));

    public string Title
    {
        get => (string)this.GetValue(TitleProperty);
        set => this.SetValue(TitleProperty, value);
    }
}
