// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LibraryCard.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Development.SampleLibrary;

using System.Windows;
using System.Windows.Controls;

/// <summary>
/// A templated control whose template (Themes/Generic.xaml) shows a footer written with {l:Localize}: the library's text (D3), and a
/// <see cref="Title"/> the app sets with {sgt:Localize} (A6).
/// </summary>
public class LibraryCard : Control
{
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(string), typeof(LibraryCard), new PropertyMetadata(string.Empty));

    static LibraryCard()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(LibraryCard), new FrameworkPropertyMetadata(typeof(LibraryCard)));
    }

    public string Title
    {
        get => (string)this.GetValue(TitleProperty);
        set => this.SetValue(TitleProperty, value);
    }

    /// <summary>
    /// Gets the footer text of the applied template.
    /// </summary>
    public string? FooterText => (this.GetTemplateChild("PART_Footer") as TextBlock)?.Text;
}
