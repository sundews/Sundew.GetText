// --------------------------------------------------------------------------------------------------------------------
// <copyright file="BindableLocalizedText.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml;

using System;
using System.ComponentModel;
using System.Diagnostics;
using Microsoft.UI.Xaml;
using Sundew.GetText.Internal;

/// <summary>
/// A live translation a WinUI binding can use as its source: what <c>{Binding Source={sgt:Localize Text=...}}</c> gets, and
/// what a property the generator did not see is bound to. Bindable under NativeAOT through CsWinRT's generated custom property provider.
/// </summary>
/// <remarks>
/// The binding holds it, and it holds its element (whose values it formats) only weakly. Bound to a property of an element, the element
/// holds it too, as it holds its other translations, so a change of the element's values refreshes it. A live text it shows from its
/// element's values is followed: it holds the live text, and the live text reaches it only weakly.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
[WinRT.GeneratedBindableCustomProperty]
public sealed partial class BindableLocalizedText : INotifyPropertyChanged, IElementTarget
{
    private static readonly PropertyChangedEventArgs TextChangedEventArgs = new PropertyChangedEventArgs(nameof(Text));
    private readonly LocalizationRequest request;
    private readonly LocalizationManager manager;
    private readonly WeakReference<DependencyObject>? element;
    private readonly string? file;
    private readonly LiveSubscription subscription;
    private readonly Action refreshIfLiveTextChanged;
    private readonly Action recheckLiveText;
    private LiveTextFollower? follower;

    /// <summary>
    /// Initializes a new instance of the <see cref="BindableLocalizedText"/> class.
    /// </summary>
    /// <param name="request">What to translate.</param>
    /// <param name="manager">The manager.</param>
    /// <param name="element">The element whose values are formatted, or <see langword="null"/>.</param>
    /// <param name="file">The XAML file of the usage, or <see langword="null"/>.</param>
    internal BindableLocalizedText(LocalizationRequest request, LocalizationManager manager, DependencyObject? element, string? file)
    {
        this.request = request;
        this.manager = manager;
        this.element = element is null ? null : new WeakReference<DependencyObject>(element);
        this.file = file;
        this.refreshIfLiveTextChanged = this.RefreshIfLiveTextChanged;
        this.recheckLiveText = this.RecheckLiveText;
        this.subscription = new LiveSubscription(manager, this.Refresh);
        this.Text = this.Compute();
    }

    /// <summary>
    /// Occurs when <see cref="Text"/> changes.
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Gets the translation.
    /// </summary>
    public string Text { get; private set; }

    /// <summary>
    /// Returns the translation.
    /// </summary>
    /// <returns>The translation.</returns>
    public override string ToString()
    {
        return this.Text;
    }

    /// <summary>
    /// Creates a live text for a property of an element and lets the element hold it, so the element's values refresh it.
    /// </summary>
    /// <param name="request">What to translate.</param>
    /// <param name="manager">The manager.</param>
    /// <param name="element">The element whose values are formatted.</param>
    /// <param name="file">The XAML file of the usage, or <see langword="null"/>.</param>
    /// <returns>The live text.</returns>
    internal static BindableLocalizedText ForElement(LocalizationRequest request, LocalizationManager manager, DependencyObject element, string? file)
    {
        var text = new BindableLocalizedText(request, manager, element, file);
        LocalizationTargets.Hold(element, text);
        return text;
    }

    /// <inheritdoc/>
    void IElementTarget.Refresh()
    {
        this.Refresh();
    }

    private string Compute()
    {
        DependencyObject? target = null;
        try
        {
            if (this.element?.TryGetTarget(out target) != true || target is null)
            {
                return this.request.Translate(this.manager, ArgumentInput.Empty, null);
            }

            var input = Localizations.ReadInput(target);
            var entry = this.file is null ? null : ArgumentNames.Table.Find(this.file, this.request.Context, this.request.Text, this.request.PluralText, input.ElementName);
            var shown = new LiveTextCollector(this.manager);
            var translation = this.request.Translate(this.manager, input, entry, shown);
            this.Follow(shown);
            return translation;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Trace.TraceWarning($"Sundew.GetText: translating {this.request} for {target?.GetType().Name ?? "a binding"} threw {exception.GetType().Name}: {exception.Message}");
            return this.request.Text;
        }
    }

    private void Follow(LiveTextCollector shown)
    {
        if (shown.Count == 0)
        {
            this.follower?.Clear();
            return;
        }

        this.follower ??= new LiveTextFollower(this.OnLiveTextChanged);
        this.follower.Follow(shown);
    }

    private void OnLiveTextChanged()
    {
        // Any thread: the change is applied on the UI thread the live text was created on.
        this.subscription.Run(this.refreshIfLiveTextChanged);
    }

    private void RefreshIfLiveTextChanged()
    {
        // The second notice of a language change already shown finds the same texts. A notice that comes before the own language change
        // (a live text of the same manager is refreshed first) waits for it, so the text is usually computed once. A change of a live
        // text's values waits too while that language change is still queued.
        var current = this.follower;
        if (current?.HasChanged() != true)
        {
            return;
        }

        if (current.IsLanguageChangePending)
        {
            this.subscription.RunLater(this.recheckLiveText);
            return;
        }

        this.Refresh();
    }

    private void RecheckLiveText()
    {
        // Usually after the own language change: the text is current, unless that change did not reach it. If this runs first, the text
        // is computed now, and the language change computes it again.
        if (this.follower?.HasChanged() == true)
        {
            this.Refresh();
        }
    }

    private void Refresh()
    {
        GC.KeepAlive(this.subscription);
        var value = this.Compute();
        if (string.Equals(value, this.Text, StringComparison.Ordinal))
        {
            return;
        }

        this.Text = value;
        this.PropertyChanged?.Invoke(this, TextChangedEventArgs);
    }
}
