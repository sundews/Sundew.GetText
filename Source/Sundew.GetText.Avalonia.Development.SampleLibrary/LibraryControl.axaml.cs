// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LibraryControl.axaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.SampleLibrary;

using global::Avalonia.Controls;

/// <summary>
/// A UserControl of the library (D1, D6), whose XAML uses the library's generated extensions.
/// </summary>
public partial class LibraryControl : UserControl
{
    public LibraryControl()
    {
        this.InitializeComponent();
    }

    public string? TextValue => this.LibraryText.Text;

    public string? PluralValue => this.LibraryPlural.Text;

    public string? ElementValue => this.LibraryElement.Text;

    public string? OverrideValue => this.LibraryOverride.Text;
}
