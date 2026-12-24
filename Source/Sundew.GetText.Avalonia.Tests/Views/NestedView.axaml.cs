// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NestedView.axaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Views;

using global::Avalonia.Controls;

/// <summary>
/// Translations that are arguments of other translations.
/// </summary>
public partial class NestedView : UserControl
{
    public NestedView()
    {
        this.InitializeComponent();
    }
}
