// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizedText.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Sundew.Base.Notifications;
using Sundew.GetText.Internal;

/// <summary>
/// A live translation of a text (gettext, or pgettext with a context): <see cref="Text"/> follows the language of its <see cref="Manager"/>.
/// </summary>
/// <remarks>
/// The text is formatted with the manager's culture if and only if it comes from an interpolated string: its arguments are its distinct
/// holes, in order of first appearance, whose named msgid is looked up and whose translation is converted to an indexed format once per
/// catalog entry (see <see cref="LocalizeFormat.Id"/>). An interpolated string without holes is formatted too, so the literal braces
/// that its msgid doubles show single. Created by <see cref="LocalizationManager.Text(string, string)"/> and its overloads, or by the generated <c>L</c> and <c>LC</c> shorthand.
/// </remarks>
public sealed partial class LocalizedText : ILocalized, INotificationOwner, ILiveValueOwner
{
    private readonly LiveValue liveValue;
    private Subscriptions? targetSubscriptions;
    private readonly MessageShape? shape;
    private readonly object?[] arguments;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizedText"/> class.
    /// </summary>
    /// <param name="manager">The manager.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="context">The context, or <see langword="null"/>.</param>
    /// <param name="text">The msgid.</param>
    /// <param name="shape">The shape of an interpolated text, or <see langword="null"/>.</param>
    /// <param name="arguments">The arguments of the shape from index 0, in an array that may be longer and is never changed; empty without a shape.</param>
    internal LocalizedText(LocalizationManager manager, string domain, string? context, string text, MessageShape? shape, object?[] arguments)
    {
        this.Manager = manager;
        this.Domain = domain;
        this.Context = context;
        this.Id = text;
        this.shape = shape;
        this.arguments = arguments;
        this.liveValue = new LiveValue(this, manager);
    }

    /// <summary>
    /// Occurs when <see cref="Text"/> changes, which it does on every culture change of its manager, when the catalogs of a domain it uses change
    /// and when an argument that is a live translation itself changes.
    /// </summary>
    /// <remarks>The translation subscribes to its manager while this event or an observer has a listener.</remarks>
    public event PropertyChangedEventHandler? PropertyChanged
    {
        add => this.liveValue.AddPropertyChanged(value);
        remove => this.liveValue.RemovePropertyChanged(value);
    }

    /// <inheritdoc/>
    public LocalizationManager Manager { get; }

    /// <summary>
    /// Gets the catalog domain the text is looked up in.
    /// </summary>
    public string Domain { get; }

    /// <summary>
    /// Gets the context (msgctxt), or <see langword="null"/>.
    /// </summary>
    public string? Context { get; }

    /// <summary>
    /// Gets the msgid; the named msgid when the text has arguments, such as <c>{done} of {total} files</c>.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets the format arguments: the distinct holes of the interpolated text, in order of first appearance; empty when the text is not formatted.
    /// </summary>
    public IReadOnlyList<object?> Arguments
    {
        get
        {
            var count = this.shape?.ArgumentCount ?? 0;
            if (count == 0)
            {
                return Array.Empty<object?>();
            }

            var arguments = new object?[count];
            Array.Copy(this.arguments, arguments, count);
            return Array.AsReadOnly(arguments);
        }
    }

    /// <summary>
    /// Gets the current translation.
    /// </summary>
    public string Text => this.liveValue.Value;

    /// <summary>
    /// Gets the subscriptions this translation keeps alive; created on the first subscription, so a translation used once as a string never allocates them.
    /// </summary>
    Subscriptions INotificationOwner.TargetSubscriptions => LiveValue.GetOrCreate(ref this.targetSubscriptions);

    LiveValue ILiveValueOwner.LiveValue => this.liveValue;

    ReadOnlySpan<object?> ILiveValueOwner.FormatArguments => this.arguments.AsSpan(0, this.shape?.ArgumentCount ?? 0);

    /// <summary>
    /// Converts the translation to its current <see cref="Text"/>.
    /// </summary>
    /// <param name="text">The translation.</param>
    [return: NotNullIfNotNull(nameof(text))]
    public static implicit operator string?(LocalizedText? text)
    {
        return text?.Text;
    }

    /// <inheritdoc/>
    public IDisposable Subscribe(IObserver<string> observer)
    {
        return this.liveValue.Subscribe(observer);
    }

    /// <summary>
    /// Returns the current <see cref="Text"/>.
    /// </summary>
    /// <returns>The current translation.</returns>
    public override string ToString()
    {
        return this.Text;
    }

    string ILiveValueOwner.Compute(LanguageState state, object?[]? shownArguments)
    {
        return this.shape is null
            ? this.Manager.Translate(state, this.Domain, this.Context, this.Id)
            : this.Manager.TranslateShaped(state, this.Domain, this.Context, this.shape, shownArguments ?? this.arguments);
    }
}
