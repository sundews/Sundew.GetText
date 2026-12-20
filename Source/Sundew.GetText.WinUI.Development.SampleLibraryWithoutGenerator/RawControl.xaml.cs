// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RawControl.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.SampleLibraryWithoutGenerator;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

public sealed partial class RawControl : UserControl
{
    public static readonly DependencyProperty DoneProperty = DependencyProperty.Register(nameof(Done), typeof(int), typeof(RawControl), new PropertyMetadata(0));

    public static readonly DependencyProperty TotalProperty = DependencyProperty.Register(nameof(Total), typeof(int), typeof(RawControl), new PropertyMetadata(0));

    public RawControl()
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

    public string RawValue => this.RawText.Text;

    public string ElementFormValue => this.ElementFormText.Text;
}
