// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizedFormat.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Sundew.Base.Notifications;
using Sundew.GetText.Internal;

/// <summary>
/// A live translation of a composite format whose arguments can change: <see cref="Value"/> follows the language of its <see cref="Manager"/>
/// and every argument set through the indexer.
/// </summary>
/// <remarks>
/// The code alternative for bound values: a view model holds a <see cref="LocalizedFormat"/> and sets <c>format[0] = userName</c> when
/// the value changes, and the view binds to <see cref="Value"/>. Created by <see cref="LocalizationManager.Format(string, LocalizeFormat)"/>,
/// <see cref="LocalizationManager.ParticularFormat(string, string, LocalizeFormat)"/> or, for a pattern known only at run time,
/// <see cref="LocalizationManager.Format(string, string)"/>, <see cref="LocalizationManager.ParticularFormat(string, string, string)"/> and
/// <see cref="LocalizationManager.Format(string, string?, string, int)"/>.
/// </remarks>
public sealed partial class LocalizedFormat : ILocalized, INotificationOwner, ILiveValueOwner
{
    private readonly LiveValue liveValue;
    private Subscriptions? targetSubscriptions;
    private readonly MessageShape? shape;
    private readonly object?[] arguments;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizedFormat"/> class.
    /// </summary>
    /// <param name="manager">The manager.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="context">The context, or <see langword="null"/>.</param>
    /// <param name="text">The msgid.</param>
    /// <param name="shape">The shape of an interpolated format, or <see langword="null"/> for a composite format string.</param>
    /// <param name="arguments">The arguments, owned by the new instance, one per argument.</param>
    internal LocalizedFormat(LocalizationManager manager, string domain, string? context, string text, MessageShape? shape, object?[] arguments)
    {
        this.Manager = manager;
        this.Domain = domain;
        this.Context = context;
        this.Text = text;
        this.shape = shape;
        this.arguments = arguments;
        this.liveValue = new LiveValue(this, manager);
    }

    /// <summary>
    /// Occurs when <see cref="Value"/> changes: on every culture change of its manager, when the catalogs of a domain it uses change and when an argument is set.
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
    /// Gets the catalog domain the format is looked up in.
    /// </summary>
    public string Domain { get; }

    /// <summary>
    /// Gets the context (msgctxt), or <see langword="null"/>.
    /// </summary>
    public string? Context { get; }

    /// <summary>
    /// Gets the msgid: the named msgid of an interpolated format, such as <c>Signed in as {name}</c>, or the composite format string.
    /// </summary>
    public string Text { get; }

    /// <summary>
    /// Gets the number of arguments.
    /// </summary>
    public int ArgumentCount => this.arguments.Length;

    /// <summary>
    /// Gets the current translation.
    /// </summary>
    public string Value => this.liveValue.Value;

    /// <summary>
    /// Gets the subscriptions this translation keeps alive; created on the first subscription, so a translation used once as a string never allocates them.
    /// </summary>
    Subscriptions INotificationOwner.TargetSubscriptions => LiveValue.GetOrCreate(ref this.targetSubscriptions);

    /// <summary>
    /// Gets or sets an argument. Setting it reformats <see cref="Value"/> and raises <see cref="PropertyChanged"/> for it on the calling thread.
    /// </summary>
    /// <remarks>
    /// For an interpolated format the index counts the distinct holes in order of first appearance, which is the argument order of its named
    /// msgid: in <c>$"{total} files: {done} of {total}"</c>, index 0 is <c>total</c> (both holes: name paths with the same name, cast,
    /// alignment and format are one argument) and index 1 is <c>done</c>. A hole that is
    /// not a name path, such as <c>{Next()}</c>, is an argument of its own each time it is written (see <see cref="LocalizeFormat.MsgId"/>). For a composite
    /// format string it is the placeholder index.
    /// </remarks>
    /// <param name="index">The index of the argument.</param>
    /// <returns>The argument.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is not less than <see cref="ArgumentCount"/>.</exception>
    public object? this[int index]
    {
        get
        {
            this.CheckIndex(index);
            lock (this.liveValue.SyncRoot)
            {
                return this.arguments[index];
            }
        }

        set
        {
            this.CheckIndex(index);
            lock (this.liveValue.SyncRoot)
            {
                this.arguments[index] = value;
                this.liveValue.InvalidateContent();
            }

            this.liveValue.NotifyInputChanged(null);
        }
    }

    /// <summary>
    /// Converts the translation to its current <see cref="Value"/>.
    /// </summary>
    /// <param name="text">The translation.</param>
    [return: NotNullIfNotNull(nameof(text))]
    public static implicit operator string?(LocalizedFormat? text)
    {
        return text?.Value;
    }

    /// <inheritdoc/>
    public IDisposable Subscribe(IObserver<string> observer)
    {
        return this.liveValue.Subscribe(observer);
    }

    /// <summary>
    /// Returns the current <see cref="Value"/>.
    /// </summary>
    /// <returns>The current translation.</returns>
    public override string ToString()
    {
        return this.Value;
    }

    string ILiveValueOwner.Compute(LanguageState state)
    {
        if (this.shape != null)
        {
            return this.Manager.TranslateShaped(state, this.Domain, this.Context, this.shape, this.arguments);
        }

        var translation = this.Manager.Translate(state, this.Domain, this.Context, this.Text);
        return this.arguments.Length == 0 ? translation : this.Manager.FormatTranslation(state, translation, this.Text, this.arguments);
    }

    private void CheckIndex(int index)
    {
        if ((uint)index >= (uint)this.arguments.Length)
        {
            throw new ArgumentOutOfRangeException(
                nameof(index),
                index,
                $"The format \"{this.Text}\" has {this.arguments.Length} argument(s). A format with arguments that are set later is created from a composite format string with a placeholder for each, or with an explicit argument count.");
        }
    }
}
