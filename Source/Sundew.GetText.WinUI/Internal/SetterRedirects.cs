// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SetterRedirects.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Microsoft.UI.Xaml;

/// <summary>
/// Keeps Style Setters live on WinUI (decision 20): <c>Value="{sgt:Localize Text=...}"</c> points the Setter at an attached slot property
/// registered at run time, and the slot's callback, which runs on every styled element, keeps the original property of that element live.
/// </summary>
/// <remarks>
/// <para>
/// Setting Setter.Value later changes neither styled elements nor elements styled afterwards, so the Setter's value cannot follow a
/// language change itself. A local value on an element wins over the style, as it does in WinUI. One slot is registered per original
/// property and translation, so a dictionary loaded per page does not register a property each time.
/// </para>
/// <para>
/// The translation is written as a local value, so when the element's style changes (another style, a ThemeResource style after a theme
/// change, a plain style, or none), the slot's target clears the value it wrote, and a new style's slot replaces a value a slot wrote;
/// only a value someone else wrote wins.
/// </para>
/// <para>
/// A Setter's text is never given argument names: they belong to the styled element, which can be in any file, so a named hole in a
/// Setter takes its value from the element form on the styled element, or stays raw (SGT3107).
/// </para>
/// </remarks>
internal static class SetterRedirects
{
    private static readonly Dictionary<SlotKey, DependencyProperty> Slots = new Dictionary<SlotKey, DependencyProperty>();
    private static int slotNumber;

    /// <summary>
    /// Redirects a Setter to a slot.
    /// </summary>
    /// <param name="setter">The Setter.</param>
    /// <param name="request">What to translate.</param>
    /// <param name="manager">The manager.</param>
    /// <returns>The value for the Setter, or <see langword="null"/> when it cannot be redirected.</returns>
    public static object? Redirect(Microsoft.UI.Xaml.Setter setter, LocalizationRequest request, LocalizationManager manager)
    {
        DependencyProperty? original;
        try
        {
            original = setter.Property;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Trace.TraceWarning($"Sundew.GetText: reading the property of a Setter for {request} threw {exception.GetType().Name}; it is translated once.");
            return null;
        }

        if (original is null)
        {
            Trace.TraceWarning($"Sundew.GetText: a Setter for {request} has no property yet (write Property before Value); it is translated once.");
            return null;
        }

        var slot = GetSlot(original, request);
        try
        {
            setter.Property = slot;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Trace.TraceWarning($"Sundew.GetText: redirecting a Setter for {request} threw {exception.GetType().Name} 0x{exception.HResult:X8}; it is translated once.");
            return null;
        }

        return new SetterRedirect(original, "Setter", request, manager);
    }

    private static DependencyProperty GetSlot(DependencyProperty original, LocalizationRequest request)
    {
        var key = new SlotKey(original, request.Domain, request.Context, request.Text, request.PluralText, request.CountName, request.NullText);
        lock (Slots)
        {
            if (!Slots.TryGetValue(key, out var slot))
            {
                var number = Interlocked.Increment(ref slotNumber);
                slot = DependencyProperty.RegisterAttached("SetterSlot" + number, typeof(object), typeof(Localizations), new PropertyMetadata(null, OnSlotChanged));
                Slots.Add(key, slot);
            }

            return slot;
        }
    }

    private static void OnSlotChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        var slot = e.Property;
        if (e.OldValue is SetterRedirect)
        {
            LocalizationTargets.Release(element, slot);
        }

        if (e.NewValue is not SetterRedirect redirect)
        {
            return;
        }

        var localValue = element.ReadLocalValue(redirect.Property);
        if (!ReferenceEquals(localValue, DependencyProperty.UnsetValue) && !LocalizationTargets.TakeOver(element, redirect.Property, localValue))
        {
            // A local value wins over the style, unless the slot of the element's previous style wrote it.
            return;
        }

        var target = new LocalizationTarget(element, TargetProperty.For(redirect.Property, redirect.PropertyName), redirect.Request, redirect.Manager, null, slot);
        target.Attach(element);
        target.Refresh();
    }

    /// <summary>
    /// The key of a slot: the original property and the translation.
    /// </summary>
    private readonly struct SlotKey : IEquatable<SlotKey>
    {
        private readonly DependencyProperty property;
        private readonly string domain;
        private readonly string? context;
        private readonly string text;
        private readonly string? pluralText;
        private readonly string? countName;
        private readonly string? nullText;

        public SlotKey(DependencyProperty property, string domain, string? context, string text, string? pluralText, string? countName, string? nullText)
        {
            this.property = property;
            this.domain = domain;
            this.context = context;
            this.text = text;
            this.pluralText = pluralText;
            this.countName = countName;
            this.nullText = nullText;
        }

        public bool Equals(SlotKey other)
        {
            return ReferenceEquals(this.property, other.property)
                && string.Equals(this.domain, other.domain, StringComparison.Ordinal)
                && string.Equals(this.context, other.context, StringComparison.Ordinal)
                && string.Equals(this.text, other.text, StringComparison.Ordinal)
                && string.Equals(this.pluralText, other.pluralText, StringComparison.Ordinal)
                && string.Equals(this.countName, other.countName, StringComparison.Ordinal)
                && string.Equals(this.nullText, other.nullText, StringComparison.Ordinal);
        }

        public override bool Equals(object? obj)
        {
            return obj is SlotKey other && this.Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this.property), this.domain, this.context, this.text, this.pluralText, this.countName, this.nullText);
        }
    }
}
