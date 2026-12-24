// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LeakControl.xaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Development.Tester.Leak;

using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using Sundew.GetText.Internal;
using Sundew.GetText.Wpf.Development.Tester.Testing;

/// <summary>
/// A control with every live form of {sgt:Localize} and {sgt:Plural} (G0-G3).
/// </summary>
public partial class LeakControl : UserControl
{
    /// <summary>
    /// The number of live objects (Binding sources and MultiBinding converters) one control creates.
    /// </summary>
    public const int LiveObjectCount = 12;

    public LeakControl()
    {
        this.InitializeComponent();
    }

    internal string PlainText => this.Plain.Text;

    /// <summary>
    /// Gets what keeps each text live: the localized object of a Binding (its Source) or the converter of a MultiBinding.
    /// </summary>
    /// <returns>The live objects.</returns>
    internal IEnumerable<object> GetLiveObjects()
    {
        foreach (var block in VisualTree.Descendants<TextBlock>(this))
        {
            if (GetLiveObject(block, TextBlock.TextProperty) is { } live)
            {
                yield return live;
            }

            foreach (var inline in block.Inlines)
            {
                if (inline is Run run && GetLiveObject(run, Run.TextProperty) is { } runLive)
                {
                    yield return runLive;
                }
            }
        }
    }

    /// <summary>
    /// Counts the elements that follow a live text.
    /// </summary>
    /// <returns>The number of elements.</returns>
    internal int CountFollowingElements()
    {
        var count = 0;
        foreach (var block in VisualTree.Descendants<TextBlock>(this))
        {
            if (LiveTextSignal.GetSet(block) is { Count: > 0 })
            {
                count++;
            }
        }

        return count;
    }

    private static object? GetLiveObject(DependencyObject target, DependencyProperty property)
    {
        return BindingOperations.GetBindingExpressionBase(target, property) switch
        {
            BindingExpression { ParentBinding.Source: ILocalized localized } => localized,
            MultiBindingExpression { ParentMultiBinding.Converter: { } converter } => converter,
            _ => null,
        };
    }
}
