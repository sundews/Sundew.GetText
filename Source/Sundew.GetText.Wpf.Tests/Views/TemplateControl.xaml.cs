// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TemplateControl.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests.Views;

using System.Windows.Controls;

/// <summary>
/// Compiled XAML with a plural in a ControlTemplate that is counted by a property of the templated control.
/// </summary>
public partial class TemplateControl : UserControl
{
    public TemplateControl()
    {
        this.InitializeComponent();
    }
}
