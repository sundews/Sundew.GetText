// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveView.axaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Views;

using global::Avalonia.Controls;

/// <summary>
/// Compiled XAML that shows live texts: as the Value, as the Converter's result and as an argument, in a style setter and a template.
/// </summary>
public partial class LiveView : UserControl
{
    public LiveView()
    {
        this.InitializeComponent();
    }
}
