// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Twin.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.Views;

using Microsoft.UI.Xaml.Controls;
using Sundew.GetText.WinUI.Development.Tester.ViewModels;

public sealed partial class Twin : UserControl
{
    public Twin()
    {
        this.InitializeComponent();
    }

    public MainViewModel ViewModel => MainViewModel.Shared;

    public string Value => this.TwinText.Text;
}
