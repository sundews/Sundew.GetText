// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveTextSignal.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Data;
using System.Windows.Threading;

/// <summary>
/// Follows the live texts a usage shows on its element: a usage that may show one gets two more children in its MultiBinding, the element
/// itself and the element's <see cref="VersionProperty"/>. The converter follows the live texts it showed on that element, and a change of
/// one bumps the version, so every such MultiBinding of the element translates again. Works per element in Style setters and templates,
/// without knowing the target property.
/// </summary>
internal static class LiveTextSignal
{
    /// <summary>
    /// The version of an element's live texts: changed each time a live text the element shows changes its text.
    /// </summary>
    public static readonly DependencyProperty VersionProperty = DependencyProperty.RegisterAttached("Version", typeof(int), typeof(LiveTextSignal), new PropertyMetadata(0));

    // Not an attached property: Convert must not set values, and the entry dies with the element.
    private static readonly ConditionalWeakTable<DependencyObject, LiveTextFollowerSet> Sets = new ConditionalWeakTable<DependencyObject, LiveTextFollowerSet>();

    /// <summary>
    /// Creates the two children a MultiBinding gets after its other children: the element, and its version.
    /// </summary>
    /// <returns>The children.</returns>
    public static (BindingBase Element, BindingBase Version) CreateChildren()
    {
        return (
            new Binding { RelativeSource = RelativeSource.Self, Mode = BindingMode.OneWay },
            new Binding { Path = new PropertyPath(VersionProperty), RelativeSource = RelativeSource.Self, Mode = BindingMode.OneWay });
    }

    /// <summary>
    /// Follows the live texts a usage showed on an element, replacing what it showed there before.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="usage">The usage (its converter).</param>
    /// <param name="shown">The live texts shown.</param>
    public static void Follow(DependencyObject element, object usage, LiveTextCollector shown)
    {
        if (!Sets.TryGetValue(element, out var set))
        {
            if (shown.Count == 0)
            {
                return;
            }

            set = Sets.GetValue(element, Create);
        }

        set.Follow(usage, shown);
    }

    /// <summary>
    /// Gets the follower set of an element, for tests.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The set, or <see langword="null"/>.</returns>
    internal static LiveTextFollowerSet? GetSet(DependencyObject element)
    {
        return Sets.TryGetValue(element, out var set) ? set : null;
    }

    private static LiveTextFollowerSet Create(DependencyObject element)
    {
        // The bump holds the element; only the element's own table entry holds the set, and the live texts reach it only weakly.
        return new LiveTextFollowerSet(new DispatcherUiThread(element.Dispatcher ?? Dispatcher.CurrentDispatcher), () => Bump(element));
    }

    private static void Bump(DependencyObject element)
    {
        try
        {
            element.SetValue(VersionProperty, (int)element.GetValue(VersionProperty) + 1);
        }
        catch (InvalidOperationException exception)
        {
            // A frozen Freezable cannot change, so it keeps the text it shows.
            Trace.TraceWarning($"Sundew.GetText: {element.GetType().Name} cannot show the change of a live text: {exception.Message}");
        }
    }
}
