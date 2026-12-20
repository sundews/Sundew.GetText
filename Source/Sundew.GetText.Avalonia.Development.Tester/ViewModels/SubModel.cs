// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SubModel.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester.ViewModels;

/// <summary>
/// A nested object, so a path such as Sub.Total names the argument Total (N1c).
/// </summary>
public sealed class SubModel : Observable
{
    private int total = 20;

    public int Total
    {
        get => this.total;
        set => this.Set(ref this.total, value);
    }
}
