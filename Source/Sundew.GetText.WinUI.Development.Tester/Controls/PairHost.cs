// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PairHost.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.Controls;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

/// <summary>
/// A control with Done and Total dependency properties, for templates in a dictionary without code-behind: they read them with
/// TemplateBinding, which needs no reflection metadata under NativeAOT.
/// </summary>
public sealed partial class PairHost : Control
{
    public static readonly DependencyProperty DoneProperty = DependencyProperty.Register(nameof(Done), typeof(int), typeof(PairHost), new PropertyMetadata(0));

    public static readonly DependencyProperty TotalProperty = DependencyProperty.Register(nameof(Total), typeof(int), typeof(PairHost), new PropertyMetadata(0));

    public int Done
    {
        get => (int)this.GetValue(DoneProperty);
        set => this.SetValue(DoneProperty, value);
    }

    public int Total
    {
        get => (int)this.GetValue(TotalProperty);
        set => this.SetValue(TotalProperty, value);
    }
}
