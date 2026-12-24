// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LeakControl.axaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester.Leak;

using System.Linq;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using Sundew.GetText.Internal;

/// <summary>
/// A control with every live form of {sgt:Localize} and {sgt:Plural} (G0-G3): fifteen objects keep its texts live.
/// The two FL elements follow live texts of the shared view model: each has a MultiBinding converter and a follower set.
/// </summary>
public partial class LeakControl : UserControl
{
    /// <summary>
    /// The number of live objects (live texts, MultiBinding converters and follower sets) one control creates.
    /// </summary>
    public const int LiveObjectCount = 15;

    public LeakControl()
    {
        this.InitializeComponent();
    }

    internal string? PlainText => this.Plain.Text;

    /// <summary>
    /// Counts the elements that follow a live text.
    /// </summary>
    /// <returns>The number of elements.</returns>
    internal int CountFollowingElements()
    {
        return this.GetVisualDescendants().OfType<TextBlock>().Count(x => LiveTextSignal.GetSet(x) is { Count: > 0 });
    }
}
