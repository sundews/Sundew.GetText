// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LibraryLabel.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.SampleLibrary;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

/// <summary>
/// A library control that app XAML localizes: <see cref="Label"/> is a dependency property, <see cref="Caption"/> a plain CLR property, which
/// the generator updates through a generated setter. It has no XAML of its own.
/// </summary>
public sealed partial class LibraryLabel : UserControl
{
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(nameof(Label), typeof(string), typeof(LibraryLabel), new PropertyMetadata(string.Empty));

    public string Label
    {
        get => (string)this.GetValue(LabelProperty);
        set => this.SetValue(LabelProperty, value);
    }

    public string Caption { get; set; } = string.Empty;
}
