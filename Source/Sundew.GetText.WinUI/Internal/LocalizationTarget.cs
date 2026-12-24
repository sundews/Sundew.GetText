// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationTarget.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Diagnostics;
using Microsoft.UI.Xaml;
using Sundew.GetText.Xaml;

/// <summary>
/// One translated property of one element: recomputes and sets it on a language change and when the element's values change.
/// </summary>
/// <remarks>
/// The element holds its targets (<see cref="Localizations.TargetsProperty"/>); a target holds its element only weakly, and the manager
/// reaches a target only through a subscription the target owns. So no strong reference leads from managed code back to the element, and
/// the element and its targets are collected together. A live text the translation shows (the Value, the Converter's result or an
/// argument) is followed: the target holds it, and it reaches the target only weakly (<see cref="LiveTextFollower"/>).
/// </remarks>
internal sealed class LocalizationTarget : IElementTarget
{
    private readonly WeakReference<DependencyObject> element;
    private readonly TargetProperty property;
    private readonly LocalizationRequest request;
    private readonly LocalizationManager manager;
    private readonly string? file;
    private LiveSubscription? subscription;
    private LiveTextFollower? follower;
    private Action? refreshIfLiveTextChanged;
    private Action? recheckLiveText;
    private string? written;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizationTarget"/> class.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="property">The property the translation is written to.</param>
    /// <param name="request">What to translate.</param>
    /// <param name="manager">The manager.</param>
    /// <param name="file">The XAML file the usage is in, or <see langword="null"/> when it is unknown.</param>
    /// <param name="slot">The setter slot that created the target, or <see langword="null"/>.</param>
    public LocalizationTarget(DependencyObject element, TargetProperty property, LocalizationRequest request, LocalizationManager manager, string? file, DependencyProperty? slot)
    {
        this.element = new WeakReference<DependencyObject>(element);
        this.property = property;
        this.request = request;
        this.manager = manager;
        this.file = file;
        this.Slot = slot;
    }

    /// <summary>Gets the setter slot that created the target, or <see langword="null"/>.</summary>
    public DependencyProperty? Slot { get; }

    /// <summary>Gets the dependency property the translation is written to, or <see langword="null"/> for a generated setter.</summary>
    public DependencyProperty? Property => this.property.DependencyProperty;

    /// <summary>
    /// Holds the target on its element and subscribes it to language changes.
    /// </summary>
    /// <param name="element">The element.</param>
    public void Attach(DependencyObject element)
    {
        LocalizationTargets.Hold(element, this);
        this.subscription = new LiveSubscription(this.manager, this.Refresh);
    }

    /// <summary>
    /// Stops the target.
    /// </summary>
    public void Detach()
    {
        this.subscription?.Unsubscribe();
        this.subscription = null;

        // A released setter slot target must never write its old text again.
        this.follower?.Clear();
        this.follower = null;
    }

    /// <summary>
    /// Computes the translation with the element's current values.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The translation.</returns>
    public string Compute(DependencyObject element)
    {
        var input = Localizations.ReadInput(element);
        var entry = this.file is null ? null : ArgumentNames.Table.Find(this.file, this.request.Context, this.request.Text, this.request.PluralText, input.ElementName);
        var shown = new LiveTextCollector(this.manager);
        var translation = this.request.Translate(this.manager, input, entry, shown);
        this.Follow(shown);
        return translation;
    }

    /// <summary>
    /// Computes the first translation, before WinUI sets it; exceptions are traced and the msgid is returned, because WinUI turns an
    /// exception thrown from ProvideValue into a generic XamlParseException.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The translation.</returns>
    public string ComputeFirst(DependencyObject element)
    {
        try
        {
            return this.Compute(element);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Trace.TraceWarning($"Sundew.GetText: translating {this.request} for {element.GetType().Name}.{this.property.Name} threw {exception.GetType().Name}: {exception.Message}");
            return this.request.Text;
        }
    }

    /// <summary>
    /// Determines whether a local value of the element is the one this target wrote, so a Setter redirect may replace or clear it: a
    /// local value someone else set wins over a style.
    /// </summary>
    /// <param name="localValue">The element's local value of <see cref="Property"/>.</param>
    /// <returns><see langword="true"/> when the target wrote it.</returns>
    public bool Wrote(object? localValue)
    {
        return this.written != null && localValue is string text && string.Equals(text, this.written, StringComparison.Ordinal);
    }

    /// <summary>
    /// Clears the element's local value of <see cref="Property"/> when it is still the one this target wrote, so the value of the
    /// element's new style, or the default, shows (a Setter redirect whose style no longer applies).
    /// </summary>
    /// <param name="element">The element.</param>
    public void ClearWritten(DependencyObject element)
    {
        var dependencyProperty = this.property.DependencyProperty;
        if (dependencyProperty is null || this.written is null)
        {
            return;
        }

        try
        {
            if (this.Wrote(element.ReadLocalValue(dependencyProperty)))
            {
                element.ClearValue(dependencyProperty);
            }
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Trace.TraceWarning($"Sundew.GetText: clearing {this.property.Name} of {element.GetType().Name} after its style changed threw {exception.GetType().Name}: {exception.Message}");
        }

        this.written = null;
    }

    /// <summary>
    /// Recomputes the translation and writes it; exceptions are traced, never thrown into WinUI.
    /// </summary>
    public void Refresh()
    {
        if (!this.element.TryGetTarget(out var target))
        {
            this.Detach();
            return;
        }

        try
        {
            var value = this.Compute(target);
            this.property.Set(target, value);
            this.written = value;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Trace.TraceWarning($"Sundew.GetText: setting {this.property.Name} of {target.GetType().Name} to {this.request} threw {exception.GetType().Name}: {exception.Message}");
        }
    }

    private void Follow(LiveTextCollector shown)
    {
        if (shown.Count == 0)
        {
            this.follower?.Clear();
            return;
        }

        if (this.subscription is null)
        {
            // Detached: nothing refreshes the target any more.
            return;
        }

        this.follower ??= new LiveTextFollower(this.OnLiveTextChanged);
        this.follower.Follow(shown);
    }

    private void OnLiveTextChanged()
    {
        // Any thread: the change is applied on the UI thread the target was attached on.
        this.subscription?.Run(this.refreshIfLiveTextChanged ??= this.RefreshIfLiveTextChanged);
    }

    private void RefreshIfLiveTextChanged()
    {
        // The second notice of a language change the target has already shown finds the same texts. A notice that comes before the
        // target's own language change (a live text of the same manager is refreshed first) waits for it, so the target usually translates
        // once. A change of a live text's values waits too while that language change is still queued.
        var current = this.follower;
        if (current?.HasChanged() != true)
        {
            return;
        }

        if (current.IsLanguageChangePending)
        {
            this.subscription?.RunLater(this.recheckLiveText ??= this.RecheckLiveText);
            return;
        }

        this.Refresh();
    }

    private void RecheckLiveText()
    {
        // Usually after the target's own language change: it shows the current texts, unless that change did not reach it. If this runs
        // first, the target is refreshed now, and its language change refreshes it again.
        if (this.follower?.HasChanged() == true)
        {
            this.Refresh();
        }
    }
}
