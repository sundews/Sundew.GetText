// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizedEnum{TEnum}.cs" company="Sundews">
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
/// A live translation of an enum value: <see cref="Text"/> follows the language of its <see cref="Manager"/> and <see cref="Member"/>.
/// </summary>
/// <remarks>
/// The text of a member of an enum marked with <see cref="LocalizedEnumAttribute"/> is its <see cref="LocalizedAttribute"/> text or its name,
/// with the enum's type name as context; any other enum shows the member name. Created by <see cref="LocalizationManager.EnumText{TEnum}(TEnum, string?)"/>.
/// </remarks>
/// <typeparam name="TEnum">The enum type.</typeparam>
public sealed partial class LocalizedEnum<TEnum> : ILocalized, INotificationOwner, ILiveValueOwner
    where TEnum : struct, Enum
{
    private static readonly PropertyChangedEventArgs MemberChangedEventArgs = new PropertyChangedEventArgs(nameof(Member));
    private readonly LiveValue liveValue;
    private Subscriptions? targetSubscriptions;
    private TEnum member;

    internal LocalizedEnum(LocalizationManager manager, TEnum member, string? context)
    {
        this.Manager = manager;
        this.member = member;
        this.Context = context;
        this.liveValue = new LiveValue(this, manager);
    }

    /// <summary>
    /// Occurs when <see cref="Text"/> or <see cref="Member"/> changes; <see cref="Text"/> changes on every culture change of its manager and
    /// when the catalogs of a domain it uses change.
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
    /// Gets the context that overrides the registered one (the enum's type name), or <see langword="null"/> to use the registered one.
    /// </summary>
    public string? Context { get; }

    /// <summary>
    /// Gets or sets the enum value. Setting it raises <see cref="PropertyChanged"/> for <see cref="Member"/> and <see cref="Text"/> on the calling thread.
    /// </summary>
    public TEnum Member
    {
        get
        {
            lock (this.liveValue.SyncRoot)
            {
                return this.member;
            }
        }

        set
        {
            lock (this.liveValue.SyncRoot)
            {
                if (EqualityComparer<TEnum>.Default.Equals(this.member, value))
                {
                    return;
                }

                this.member = value;
                this.liveValue.InvalidateContent(false);
            }

            this.liveValue.NotifyInputChanged(MemberChangedEventArgs, false);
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

    string ILiveValueOwner.Id => this.Member.ToString();

    ReadOnlySpan<object?> ILiveValueOwner.FormatArguments => default;

    /// <summary>
    /// Converts the translation to its current <see cref="Text"/>.
    /// </summary>
    /// <param name="text">The translation.</param>
    [return: NotNullIfNotNull(nameof(text))]
    public static implicit operator string?(LocalizedEnum<TEnum>? text)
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
        return this.Manager.GetEnumString(state, this.member, this.Context);
    }
}
