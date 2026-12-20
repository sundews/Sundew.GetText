// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RawControl.axaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.SampleLibraryWithoutGenerator;

using System.Linq;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;

/// <summary>
/// A UserControl of a library without the Avalonia generator (D4).
/// </summary>
public partial class RawControl : UserControl
{
    public RawControl()
    {
        this.InitializeComponent();
    }

    public string? TextValue => this.RawText.Text;

    public string? NamedValue => this.RawNamed.Text;

    /// <summary>
    /// Gets the text of the DataTemplate instance.
    /// </summary>
    public string? TemplatedValue => this.RawTemplated.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault()?.Text;
}
