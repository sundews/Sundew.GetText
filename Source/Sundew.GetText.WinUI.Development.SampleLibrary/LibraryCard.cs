// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LibraryCard.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.SampleLibrary;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

/// <summary>
/// A templated control whose template is in Themes/Generic.xaml, a theme dictionary loaded without Source: the file of a usage in it is
/// found by the dictionary's keys (decision 25 never ran this case).
/// </summary>
public sealed partial class LibraryCard : Control
{
    public static readonly DependencyProperty DoneProperty = DependencyProperty.Register(nameof(Done), typeof(int), typeof(LibraryCard), new PropertyMetadata(0));

    public static readonly DependencyProperty TotalProperty = DependencyProperty.Register(nameof(Total), typeof(int), typeof(LibraryCard), new PropertyMetadata(0));

    public LibraryCard()
    {
        this.DefaultStyleKey = typeof(LibraryCard);
    }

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

    public TextBlock? TitleBlock { get; private set; }

    public TextBlock? NamedBlock { get; private set; }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        this.TitleBlock = this.GetTemplateChild("PART_Title") as TextBlock;
        this.NamedBlock = this.GetTemplateChild("PART_Named") as TextBlock;
    }
}
