// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RawControl.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Development.SampleLibraryWithoutGenerator;

using System;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Navigation;

/// <summary>
/// A UserControl of a library without the WPF generator (D4).
/// </summary>
public partial class RawControl : UserControl
{
    public RawControl()
    {
        this.InitializeComponent();
    }

    public string TextValue => this.RawText.Text;

    public string NamedValue => this.RawNamed.Text;

    /// <summary>
    /// Gets the text of the DataTemplate instance.
    /// </summary>
    public string? TemplatedValue => VisualTreeHelper.GetChildrenCount(this.RawTemplated) == 0 ? null : FindText(this.RawTemplated);

    /// <summary>
    /// Gets the base URI WPF gave this control's XAML (D7).
    /// </summary>
    public Uri? XamlUri => BaseUriHelper.GetBaseUri(this);

    private static string? FindText(System.Windows.DependencyObject root)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is TextBlock block)
            {
                return block.Text;
            }

            if (FindText(child) is { } text)
            {
                return text;
            }
        }

        return null;
    }
}
