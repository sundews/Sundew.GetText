// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LibraryControl.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.SampleLibrary;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

public sealed partial class LibraryControl : UserControl
{
    public static readonly DependencyProperty DoneProperty = DependencyProperty.Register(nameof(Done), typeof(int), typeof(LibraryControl), new PropertyMetadata(0));

    public static readonly DependencyProperty TotalProperty = DependencyProperty.Register(nameof(Total), typeof(int), typeof(LibraryControl), new PropertyMetadata(0));

    public LibraryControl()
    {
        this.InitializeComponent();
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

    public string OpenTextValue => this.OpenText.Text;
}
