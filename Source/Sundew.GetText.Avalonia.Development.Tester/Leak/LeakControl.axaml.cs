// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LeakControl.axaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester.Leak;

using global::Avalonia.Controls;

/// <summary>
/// A control with every live form of {sgt:Localize} and {sgt:Plural} (G0-G3): ten objects keep its texts live.
/// </summary>
public partial class LeakControl : UserControl
{
    /// <summary>
    /// The number of live objects (live texts and MultiBinding converters) one control creates.
    /// </summary>
    public const int LiveObjectCount = 10;

    public LeakControl()
    {
        this.InitializeComponent();
    }

    internal string? PlainText => this.Plain.Text;
}
