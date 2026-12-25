// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizedPlural.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Sundew.Base.Notifications;
using Sundew.GetText.Internal;

/// <summary>
/// A live plural translation (ngettext, or npgettext with a context): <see cref="Text"/> follows the language of its <see cref="Manager"/>
/// and the form follows <see cref="Count"/>.
/// </summary>
/// <remarks>
/// A plural is always formatted, with one argument list for every form: the distinct holes of the interpolated plural text and then those
/// only in the singular text, in order of first appearance, or <c>[Count]</c> when there are none. The interpolated texts are looked up by
/// their named msgids, and every form of the translation is converted to an indexed format (see <see cref="LocalizeFormat.Id"/>).
/// Created by <see cref="LocalizationManager.Plural(string, string, string, long, string?)"/> and its overloads, or by the generated <c>LN</c> and <c>LNC</c> shorthand.
/// </remarks>
public sealed partial class LocalizedPlural : ILocalized, INotificationOwner, ILiveValueOwner
{
    private static readonly PropertyChangedEventArgs CountChangedEventArgs = new PropertyChangedEventArgs(nameof(Count));
    private readonly LiveValue liveValue;
    private Subscriptions? targetSubscriptions;
    private readonly MessageShape? shape;
    private readonly object?[]? explicitArguments;
    private readonly ulong countHoles;
    private readonly TypeCode[]? countHoleTypes;
    private long count;
    private string? unmatchedCountExpression;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizedPlural"/> class.
    /// </summary>
    /// <param name="manager">The manager.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="context">The context, or <see langword="null"/>.</param>
    /// <param name="text">The msgid.</param>
    /// <param name="pluralText">The msgid_plural.</param>
    /// <param name="shape">The shape of an interpolated plural with arguments, or <see langword="null"/> when the arguments are <c>[Count]</c>.</param>
    /// <param name="arguments">The arguments of the shape, owned by the new instance, or <see langword="null"/>.</param>
    /// <param name="countHoles">The mask of the arguments written like the count.</param>
    /// <param name="countExpression">The source text of the count, or <see langword="null"/>.</param>
    /// <param name="count">The count.</param>
    internal LocalizedPlural(LocalizationManager manager, string domain, string? context, string text, string pluralText, MessageShape? shape, object?[]? arguments, ulong countHoles, string? countExpression, long count)
    {
        this.Manager = manager;
        this.Domain = domain;
        this.Context = context;
        this.Id = text;
        this.PluralId = pluralText;
        this.count = count;
        if (shape != null && arguments != null && arguments.Length > 0)
        {
            this.shape = shape;
            this.explicitArguments = arguments;
            this.countHoles = countHoles;
            if (countHoles != 0)
            {
                // The type each count argument was written with, so that a count that once did not fit it gets it back when it fits again.
                this.countHoleTypes = new TypeCode[Math.Min(arguments.Length, 64)];
                for (var i = 0; i < this.countHoleTypes.Length; i++)
                {
                    this.countHoleTypes[i] = (countHoles & (1UL << i)) != 0 && arguments[i] is not Enum ? Convert.GetTypeCode(arguments[i]) : TypeCode.Empty;
                }
            }
            else
            {
                // Kept only to name the count in the warning traced on the first change of Count; a matched plural keeps no text.
                this.unmatchedCountExpression = countExpression;
            }
        }

        this.liveValue = new LiveValue(this, manager);
    }

    /// <summary>
    /// Occurs when <see cref="Text"/> or <see cref="Count"/> changes; <see cref="Text"/> changes on every culture change of its manager and
    /// when the catalogs of a domain it uses change, and when an argument that is a live translation itself changes.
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
    /// Gets the msgid (the singular text).
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets the msgid_plural (the plural text).
    /// </summary>
    public string PluralId { get; }

    /// <summary>
    /// Gets the format arguments: the distinct holes of the plural text and then those only in the singular text, in order of first
    /// appearance, or <c>[Count]</c> when there are none.
    /// </summary>
    public IReadOnlyList<object?> Arguments
    {
        get
        {
            lock (this.liveValue.SyncRoot)
            {
                return this.explicitArguments is null ? new object?[] { this.count } : (object?[])this.explicitArguments.Clone();
            }
        }
    }

    /// <summary>
    /// Gets or sets the number that selects the plural form. Setting it also replaces the count among the arguments and raises
    /// <see cref="PropertyChanged"/> for <see cref="Count"/> and <see cref="Text"/> on the calling thread.
    /// </summary>
    /// <remarks>
    /// Without interpolation arguments the arguments are <c>[Count]</c>. With them, the arguments replaced are those written like the count
    /// in the call that created the plural: <c>LN($"{done} of {total} file", $"{done} of {total} files", total)</c> replaces <c>total</c>,
    /// and every argument written that way when there are several. A name path matches the count when it has the count's name, so
    /// <c>this.</c>, <c>base.</c>, <c>!</c>, <c>?.</c>, whitespace, parentheses and a cast to an integral type do not matter; any other
    /// expression must be written like the count, up to whitespace, parentheses around the whole expression and such a cast. When no argument
    /// is written like the count, only the form follows it and a warning is traced; the analyzer reports such calls as SGT0004, and also a
    /// hole with the count's name that binds another value, such as <c>this.n</c> and a parameter <c>n</c>. Arguments after the 64th are
    /// never replaced.
    /// <para>
    /// The texts are the ones the compiler writes into the call that creates the plural. A method of your own that passes a format and a count
    /// on, such as <c>MyLN(LocalizeFormat text, LocalizeFormat pluralText, long count) =&gt; LN(text, pluralText, count)</c>, gives the count
    /// text <c>count</c>, which no hole matches; let it take <c>[CallerArgumentExpression("count")] string? countExpression = null</c> and pass
    /// that on as the <c>countExpression</c> argument. Any other argument for <c>countExpression</c>, such as a text or <see langword="null"/>
    /// written in the call, or such a parameter passed on with texts written in the call, is reported by the analyzer as error SGT0011.
    /// </para>
    /// </remarks>
    public long Count
    {
        get
        {
            lock (this.liveValue.SyncRoot)
            {
                return this.count;
            }
        }

        set
        {
            var isLiveTextReplaced = false;
            lock (this.liveValue.SyncRoot)
            {
                if (this.count == value)
                {
                    return;
                }

                var arguments = this.explicitArguments;
                if (arguments != null && this.countHoleTypes != null)
                {
                    for (var i = 0; i < this.countHoleTypes.Length; i++)
                    {
                        if ((this.countHoles & (1UL << i)) != 0)
                        {
                            isLiveTextReplaced |= LiveArgument.IsLive(arguments[i]);
                            arguments[i] = ConvertCount(value, this.countHoleTypes[i]);
                        }
                    }
                }
                else if (this.unmatchedCountExpression != null)
                {
                    Trace.TraceWarning($"Sundew.GetText: no hole of the plural \"{this.PluralId}\" is written like its count '{this.unmatchedCountExpression}', so setting Count changes only the form, not the arguments (see SGT0004).");
                    this.unmatchedCountExpression = null;
                }

                this.count = value;
                this.liveValue.InvalidateContent(isLiveTextReplaced);
            }

            this.liveValue.NotifyInputChanged(CountChangedEventArgs, isLiveTextReplaced);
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

    ReadOnlySpan<object?> ILiveValueOwner.FormatArguments => this.explicitArguments;

    /// <summary>
    /// Converts the translation to its current <see cref="Text"/>.
    /// </summary>
    /// <param name="text">The translation.</param>
    [return: NotNullIfNotNull(nameof(text))]
    public static implicit operator string?(LocalizedPlural? text)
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
        if (this.shape != null)
        {
            return this.Manager.TranslatePluralShaped(state, this.Domain, this.Context, this.shape, this.count, shownArguments ?? this.explicitArguments!);
        }

        var translation = this.Manager.TranslatePlural(state, this.Domain, this.Context, this.Id, this.PluralId, this.count);
        return this.Manager.FormatTranslation(state, translation, this.count == 1 ? this.Id : this.PluralId, new object?[] { this.count });
    }

    /// <summary>
    /// Converts the new count to the type the argument was written with, so that its format still applies, or keeps it a <see cref="long"/> when it does not fit.
    /// </summary>
    private static object ConvertCount(long count, TypeCode type)
    {
        try
        {
            return type switch
            {
                TypeCode.Int32 => checked((int)count),
                TypeCode.Int16 => checked((short)count),
                TypeCode.SByte => checked((sbyte)count),
                TypeCode.Byte => checked((byte)count),
                TypeCode.UInt16 => checked((ushort)count),
                TypeCode.UInt32 => checked((uint)count),
                TypeCode.UInt64 => checked((ulong)count),
                _ => count,
            };
        }
        catch (OverflowException)
        {
            return count;
        }
    }
}
