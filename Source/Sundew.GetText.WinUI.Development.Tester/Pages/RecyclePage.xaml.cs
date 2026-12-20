// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RecyclePage.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.Pages;

using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Controls;
using Sundew.GetText.WinUI.Development.Tester.ViewModels;

public sealed partial class RecyclePage : UserControl
{
    public RecyclePage()
    {
        this.InitializeComponent();
        this.Items = CreateItems(0);
        this.PairList.ItemsSource = this.Items;
    }

    public List<Pair> Items { get; private set; }

    public ListView ListView => this.PairList;

    public void ReplaceItems()
    {
        this.Items = CreateItems(5000);
        this.PairList.ItemsSource = this.Items;
    }

    private static List<Pair> CreateItems(int offset)
    {
        return Enumerable.Range(0, 2000).Select(index => new Pair(offset + index, 100000 + offset + index)).ToList();
    }
}
