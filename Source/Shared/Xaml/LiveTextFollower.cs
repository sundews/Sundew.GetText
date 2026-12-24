// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveTextFollower.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading;

/// <summary>
/// Follows the live texts one usage showed on one element: tells its owner when one of them changes its text.
/// </summary>
/// <remarks>
/// <para>
/// The element side holds the follower, the follower holds a relay per live text, and each relay holds its live text: the element may
/// keep a live text alive. A live text has one <see cref="INotifyPropertyChanged.PropertyChanged"/> handler for all the relays that
/// follow it, which reaches them only weakly: a live text never keeps the element alive. Relays whose element was dropped are removed
/// in one pass when the live text raises, and while new relays are added, so a long-lived live text shown by many short-lived elements
/// does not gather them; the handler is removed when no relay is left.
/// </para>
/// <para>
/// <see cref="Follow"/>, <see cref="HasChanged"/> and <see cref="Clear"/> run on the UI thread; the change callback runs on the thread
/// the live text raised on, so the owner marshals it.
/// </para>
/// </remarks>
internal sealed class LiveTextFollower
{
    private readonly Action changed;
    private Relay[] relays = Array.Empty<Relay>();
    private LocalizationManager? manager;
    private CultureInfo? culture;

    /// <summary>
    /// Initializes a new instance of the <see cref="LiveTextFollower"/> class.
    /// </summary>
    /// <param name="changed">Called when a followed live text raises a change of its text, on the thread it raised on.</param>
    public LiveTextFollower(Action changed)
    {
        this.changed = changed;
    }

    /// <summary>
    /// Gets a value indicating whether no live text is followed.
    /// </summary>
    public bool IsEmpty => this.relays.Length == 0;

    /// <summary>
    /// Gets the number of live texts followed.
    /// </summary>
    public int Count => this.relays.Length;

    /// <summary>
    /// Gets a value indicating whether the usage's manager changed its language after the last translation began. The usage's own
    /// language signal then translates it again, so a change of a followed live text can wait for that translation (when the live text
    /// raises its change before the signal, as a live text of the same manager does): one translation per language change, not two.
    /// </summary>
    /// <remarks>
    /// The language is compared by reference, as the manager changes it. A change back to the same language reads as no change, which
    /// only costs a second translation.
    /// </remarks>
    public bool IsLanguageChangePending => this.manager is not null && !ReferenceEquals(this.manager.Culture, this.culture);

    /// <summary>
    /// Follows the live texts a translation showed: keeps those still shown (with the text shown now), stops following the others and
    /// starts following the new ones.
    /// </summary>
    /// <param name="shown">The live texts shown, or <see langword="null"/> for none.</param>
    public void Follow(LiveTextCollector? shown)
    {
        var count = shown?.Count ?? 0;
        if (count == 0)
        {
            this.Clear();
            return;
        }

        this.manager = shown!.Manager;
        this.culture = shown.Culture;

        var current = this.relays;
        var updated = new Relay[count];
        for (var index = 0; index < count; index++)
        {
            var live = shown![index];
            var relay = Find(current, live);
            if (relay is null)
            {
                relay = new Relay(this, live);
                relay.Subscribe();
            }

            relay.Shown = shown.ShownText(index);
            updated[index] = relay;
        }

        // The array is replaced, never changed, so a check that runs while a change is delivered sees a consistent set.
        this.relays = updated;
        foreach (var relay in current)
        {
            if (Array.IndexOf(updated, relay) < 0)
            {
                relay.Unsubscribe();
            }
        }
    }

    /// <summary>
    /// Determines whether a followed live text has another text than the one shown: false for the second notice of a language change
    /// the element has already shown.
    /// </summary>
    /// <returns><see langword="true"/> when the element must translate again.</returns>
    public bool HasChanged()
    {
        foreach (var relay in this.relays)
        {
            if (relay.HasChanged())
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Stops following every live text.
    /// </summary>
    public void Clear()
    {
        var current = this.relays;
        if (current.Length == 0)
        {
            return;
        }

        this.relays = Array.Empty<Relay>();
        foreach (var relay in current)
        {
            relay.Unsubscribe();
        }
    }

    /// <summary>
    /// For tests: the number of relays the handler of a live text holds, including those not yet removed, and whether the handler is on
    /// the live text.
    /// </summary>
    /// <param name="live">The live text.</param>
    /// <returns>The number of relays and whether the handler is subscribed.</returns>
    internal static (int Relays, bool Subscribed) GetListeners(ILocalized live)
    {
        return Listeners.Get(live);
    }

    private static Relay? Find(Relay[] relays, ILocalized live)
    {
        foreach (var relay in relays)
        {
            if (ReferenceEquals(relay.Source, live))
            {
                return relay;
            }
        }

        return null;
    }

    private void OnChanged()
    {
        try
        {
            this.changed();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Never thrown into the setter of a view model, which raised the change.
            Trace.TraceWarning($"Sundew.GetText: following a live text threw {exception.GetType().Name}: {exception.Message}");
        }
    }

    /// <summary>
    /// The link from one live text back to its follower: weak, so the live text never keeps the element alive.
    /// </summary>
    private sealed class Relay
    {
        private readonly WeakReference<LiveTextFollower> owner;
        private Listeners? listeners;
        private int subscribed;

        public Relay(LiveTextFollower owner, ILocalized source)
        {
            this.owner = new WeakReference<LiveTextFollower>(owner);
            this.Source = source;
        }

        public ILocalized Source { get; }

        public string Shown { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the relay is subscribed: set only under the lock of its <see cref="Listeners"/>.
        /// </summary>
        public bool IsSubscribed
        {
            get => Volatile.Read(ref this.subscribed) == 1;
            set => Volatile.Write(ref this.subscribed, value ? 1 : 0);
        }

        /// <summary>
        /// Gets a value indicating whether the follower was collected: its element is gone.
        /// </summary>
        public bool IsOrphaned => !this.owner.TryGetTarget(out _);

        public void Subscribe()
        {
            this.listeners = Listeners.Add(this);
        }

        public void Unsubscribe()
        {
            this.listeners?.Remove(this);
        }

        public bool HasChanged()
        {
            try
            {
                return !string.Equals(this.Source.Text ?? string.Empty, this.Shown, StringComparison.Ordinal);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                Trace.TraceWarning($"Sundew.GetText: reading a followed live text threw {exception.GetType().Name}: {exception.Message}");
                return false;
            }
        }

        public void OnSourceChanged()
        {
            // The handler delivers a snapshot of the relays, so a relay that was just unsubscribed can still be called.
            if (!this.IsSubscribed)
            {
                return;
            }

            if (this.owner.TryGetTarget(out var follower))
            {
                follower.OnChanged();
            }
            else
            {
                // The element is gone: the live text no longer carries this relay.
                this.Unsubscribe();
            }
        }
    }

    /// <summary>
    /// The one <see cref="INotifyPropertyChanged.PropertyChanged"/> handler of a live text for every relay that follows it, like the weak
    /// event managers of WPF and Avalonia. It holds the relays weakly and removes those that are gone in one pass: when the live text
    /// raises, and when the list has doubled since it was last cleaned while relays are added. Its own lock guards the list; the handler is
    /// added and removed under another, which a raise never waits for, so a live text that raises under its own lock cannot deadlock.
    /// </summary>
    private sealed class Listeners
    {
        private const int MinimumCleanAt = 8;
        private static readonly ConditionalWeakTable<ILocalized, Listeners> All = new ConditionalWeakTable<ILocalized, Listeners>();
        private static readonly ConditionalWeakTable<ILocalized, Listeners>.CreateValueCallback Create = live => new Listeners(live);
        private readonly ILocalized source;
        private readonly PropertyChangedEventHandler handler;
        private readonly object gate = new object();
        private readonly object subscriptionGate = new object();
        private readonly List<WeakReference<Relay>> relays = new List<WeakReference<Relay>>(1);
        private int active;
        private int cleanAt = MinimumCleanAt;
        private bool isSubscribed;

        private Listeners(ILocalized source)
        {
            // The table holds the listeners as long as the live text lives; the reference back to it does not keep it alive.
            this.source = source;
            this.handler = this.OnPropertyChanged;
        }

        public static Listeners Add(Relay relay)
        {
            var listeners = All.GetValue(relay.Source, Create);
            lock (listeners.gate)
            {
                if (listeners.relays.Count >= listeners.cleanAt)
                {
                    listeners.Clean(null);
                    listeners.cleanAt = Math.Max(MinimumCleanAt, listeners.relays.Count * 2);
                }

                listeners.relays.Add(new WeakReference<Relay>(relay));
                relay.IsSubscribed = true;
                listeners.active++;
            }

            listeners.Synchronize(true);
            return listeners;
        }

        public static (int Relays, bool Subscribed) Get(ILocalized live)
        {
            if (!All.TryGetValue(live, out var listeners))
            {
                return (0, false);
            }

            lock (listeners.subscriptionGate)
            {
                lock (listeners.gate)
                {
                    return (listeners.relays.Count, listeners.isSubscribed);
                }
            }
        }

        public void Remove(Relay relay)
        {
            lock (this.gate)
            {
                if (!relay.IsSubscribed)
                {
                    return;
                }

                // The entry itself goes in the next clean; with none left, all go now.
                relay.IsSubscribed = false;
                this.active--;
                if (this.active == 0)
                {
                    this.relays.Clear();
                    this.cleanAt = MinimumCleanAt;
                }
            }

            this.Synchronize(true);
        }

        /// <summary>
        /// Removes the relays that are gone or unsubscribed, and counts the others. Called under <see cref="gate"/>.
        /// </summary>
        /// <param name="kept">Gets the relays kept, or <see langword="null"/>.</param>
        private void Clean(List<Relay>? kept)
        {
            var count = 0;
            for (var index = 0; index < this.relays.Count; index++)
            {
                var reference = this.relays[index];
                if (!reference.TryGetTarget(out var relay) || !relay.IsSubscribed)
                {
                    continue;
                }

                if (relay.IsOrphaned)
                {
                    relay.IsSubscribed = false;
                    continue;
                }

                kept?.Add(relay);
                this.relays[count++] = reference;
            }

            this.relays.RemoveRange(count, this.relays.Count - count);
            this.active = count;
        }

        /// <summary>
        /// Adds the handler to the live text while a relay is subscribed, and removes it when none is.
        /// </summary>
        /// <param name="wait">Whether to wait for another thread that adds or removes it; a raise does not, and that thread checks again.</param>
        private void Synchronize(bool wait)
        {
            if (wait)
            {
                Monitor.Enter(this.subscriptionGate);
            }
            else if (!Monitor.TryEnter(this.subscriptionGate))
            {
                return;
            }

            try
            {
                bool listening;
                lock (this.gate)
                {
                    listening = this.active > 0;
                }

                if (listening == this.isSubscribed)
                {
                    return;
                }

                if (listening)
                {
                    this.source.PropertyChanged += this.handler;
                }
                else
                {
                    this.source.PropertyChanged -= this.handler;
                }

                this.isSubscribed = listening;
            }
            finally
            {
                Monitor.Exit(this.subscriptionGate);
            }
        }

        private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            // Only the text: a live text also announces its inputs (Count, Member, an argument), then its text.
            if (!string.IsNullOrEmpty(e.PropertyName) && e.PropertyName != nameof(ILocalized.Text))
            {
                return;
            }

            var kept = new List<Relay>(1);
            bool none;
            lock (this.gate)
            {
                this.Clean(kept);
                none = this.active == 0;
            }

            if (none)
            {
                this.Synchronize(false);
                return;
            }

            foreach (var relay in kept)
            {
                relay.OnSourceChanged();
            }
        }
    }
}
