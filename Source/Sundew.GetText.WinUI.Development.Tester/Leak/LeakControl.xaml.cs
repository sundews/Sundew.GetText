// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LeakControl.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.Leak;

using Microsoft.UI.Xaml.Controls;
using Sundew.GetText.WinUI.Development.Tester.ViewModels;

public sealed partial class LeakControl : UserControl
{
    public LeakControl()
    {
        this.InitializeComponent();
    }

    public MainViewModel ViewModel => MainViewModel.Shared;

    public TextBlock Text => this.LeakText;

    public TextBlock ElementForm => this.LeakElementForm;

    public TextBlock Styled => this.LeakStyled;

    public TextBlock Converted => this.LeakConverted;

    public TextBlock LiveValue => this.LeakLiveValue;

    public TextBlock LiveConverted => this.LeakLiveConverted;
}
