// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationTargets.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.Collections.Generic;
using Microsoft.UI.Xaml;

/// <summary>
/// The translations an element holds, in <see cref="Localizations.TargetsProperty"/>.
/// </summary>
/// <remarks>The list is a <see cref="List{T}"/> of <see cref="object"/>, the form that crossed into WinUI under NativeAOT in the prototypes.</remarks>
internal static class LocalizationTargets
{
    /// <summary>
    /// Holds a target on its element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="target">The target.</param>
    public static void Hold(DependencyObject element, IElementTarget target)
    {
        if (element.GetValue(Localizations.TargetsProperty) is not List<object> targets)
        {
            targets = new List<object>();
            element.SetValue(Localizations.TargetsProperty, targets);
        }

        targets.Add(target);
    }

    /// <summary>
    /// Refreshes every translation of an element, after one of its values changed.
    /// </summary>
    /// <param name="element">The element.</param>
    public static void Refresh(DependencyObject element)
    {
        if (element.GetValue(Localizations.TargetsProperty) is not List<object> targets)
        {
            return;
        }

        foreach (var target in targets.ToArray())
        {
            ((IElementTarget)target).Refresh();
        }
    }

    /// <summary>
    /// Stops and drops the translations a setter slot created on an element, when the element's style changes, and clears the values
    /// they wrote, so the new style's value or the default shows.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="slot">The slot.</param>
    public static void Release(DependencyObject element, DependencyProperty slot)
    {
        if (element.GetValue(Localizations.TargetsProperty) is not List<object> targets)
        {
            return;
        }

        for (var index = targets.Count - 1; index >= 0; index--)
        {
            if (targets[index] is LocalizationTarget target && ReferenceEquals(target.Slot, slot))
            {
                target.Detach();
                targets.RemoveAt(index);
                target.ClearWritten(element);
            }
        }
    }

    /// <summary>
    /// Stops and drops the setter slot translations of an element that wrote its current local value of a property, so the slot of a
    /// new style takes over, whichever order WinUI changes the slots in.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="property">The original property of the Setter.</param>
    /// <param name="localValue">The element's local value of the property.</param>
    /// <returns><see langword="true"/> when a slot translation wrote the local value; <see langword="false"/> when someone else did.</returns>
    public static bool TakeOver(DependencyObject element, DependencyProperty property, object? localValue)
    {
        if (element.GetValue(Localizations.TargetsProperty) is not List<object> targets)
        {
            return false;
        }

        var tookOver = false;
        for (var index = targets.Count - 1; index >= 0; index--)
        {
            if (targets[index] is LocalizationTarget { Slot: not null } target && ReferenceEquals(target.Property, property) && target.Wrote(localValue))
            {
                target.Detach();
                targets.RemoveAt(index);
                tookOver = true;
            }
        }

        return tookOver;
    }
}
