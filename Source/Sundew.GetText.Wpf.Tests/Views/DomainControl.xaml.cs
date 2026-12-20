// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DomainControl.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests.Views;

using System.Windows.Controls;

/// <summary>
/// Compiled XAML whose {sgt:Localize} has no Domain: it gets the domain of its assembly from its pack URI.
/// </summary>
public partial class DomainControl : UserControl
{
    public DomainControl()
    {
        this.InitializeComponent();
    }
}
