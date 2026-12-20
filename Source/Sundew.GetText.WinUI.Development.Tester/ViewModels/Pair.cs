// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Pair.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.ViewModels;

/// <summary>
/// An item of the templates: x:Bind reads it, and {Binding} (App.xaml) needs the bindable attribute under NativeAOT.
/// </summary>
[WinRT.GeneratedBindableCustomProperty]
public sealed partial class Pair
{
    public Pair(int done, int total)
    {
        this.Done = done;
        this.Total = total;
    }

    public int Done { get; }

    public int Total { get; }
}
