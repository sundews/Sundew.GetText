// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Row.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Development.Tester.ViewModels;

/// <summary>
/// A row of the DataTemplate and DataGrid checks (T1, A7).
/// </summary>
public sealed class Row : Observable
{
    private string name;

    public Row(string name)
    {
        this.name = name;
    }

    public string Name
    {
        get => this.name;
        set => this.Set(ref this.name, value);
    }
}
