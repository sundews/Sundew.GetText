// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LeakBaseline.axaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester.Leak;

using global::Avalonia.Controls;

/// <summary>
/// The baseline of the lifetime checks (G2).
/// </summary>
public partial class LeakBaseline : UserControl
{
    public LeakBaseline()
    {
        this.InitializeComponent();
    }
}
