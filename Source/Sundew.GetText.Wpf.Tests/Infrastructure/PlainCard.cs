// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PlainCard.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests.Infrastructure;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

/// <summary>
/// A control with a property of each kind: a plain one, dependency properties with a public and a private field, and one that takes a binding.
/// </summary>
public sealed class PlainCard : Border
{
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(nameof(Header), typeof(string), typeof(PlainCard));

    private static readonly DependencyProperty HiddenProperty = DependencyProperty.Register(nameof(Hidden), typeof(string), typeof(PlainCard));

    public string? Header
    {
        get => (string?)this.GetValue(HeaderProperty);
        set => this.SetValue(HeaderProperty, value);
    }

    public string? Hidden
    {
        get => (string?)this.GetValue(HiddenProperty);
        set => this.SetValue(HiddenProperty, value);
    }

    public string? Caption { get; set; }

    public BindingBase? Slot { get; set; }
}
