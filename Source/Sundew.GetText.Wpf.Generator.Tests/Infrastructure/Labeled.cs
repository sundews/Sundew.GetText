// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Labeled.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Generator.Tests.Infrastructure;

using System.Windows;
using System.Windows.Controls;

/// <summary>
/// A control in a referenced assembly whose dependency property is private.
/// </summary>
public class Labeled : Border
{
    private static readonly DependencyProperty CaptionProperty = DependencyProperty.Register(nameof(Caption), typeof(string), typeof(Labeled));

    public string? Caption
    {
        get => (string?)this.GetValue(CaptionProperty);
        set => this.SetValue(CaptionProperty, value);
    }
}
