// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RawCard.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Development.SampleLibraryWithoutGenerator;

using System.Windows;
using System.Windows.Controls;

/// <summary>
/// A templated control whose template in Themes/Generic.xaml uses {sgt:Localize}: Generic.xaml has no pack URI, so the domain comes from
/// the assembly of the XAML writer (D5).
/// </summary>
public class RawCard : Control
{
    static RawCard()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(RawCard), new FrameworkPropertyMetadata(typeof(RawCard)));
    }

    /// <summary>
    /// Gets the footer text of the applied template.
    /// </summary>
    public string? FooterText => (this.GetTemplateChild("PART_Footer") as TextBlock)?.Text;
}
