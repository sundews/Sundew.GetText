// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveValue.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Sundew.Base.Notifications;

/// <summary>
/// The machinery every live translation shares: the value is computed lazily and kept as a versioned snapshot, the manager's
/// <see cref="LocalizationManager.LocalizationInvalidated"/> event is subscribed only while something listens, and changes are
/// delivered on the captured <see cref="SynchronizationContext"/>.
/// </summary>
/// <remarks>
/// Reading <see cref="Value"/> is always correct: it recomputes when the language, the registered catalogs, the owner's inputs or the text
/// of a live text among them changed since the snapshot. Notifications only tell listeners to read again. The lock is this instance, which
/// is never exposed. No live text is read while it is held: two threads that read texts which are arguments of each other would deadlock.
/// </remarks>
internal sealed class LiveValue
{
    private const int MaximumAttempts = 4;
    private static readonly ConditionalWeakTable<LiveValue, object> TracedCircles = new ConditionalWeakTable<LiveValue, object>();
    private static readonly PropertyChangedEventArgs TextChangedEventArgs = new PropertyChangedEventArgs(nameof(ILocalized.Text));
    private readonly ILiveValueOwner owner;
    private readonly LocalizationManager manager;
    private Snapshot? snapshot;
    private int contentVersion;
    private SynchronizationContext? synchronizationContext;
    private int synchronizationContextThreadId;
    private PropertyChangedEventHandler? propertyChanged;
    private IObserver<string>[] observers = Array.Empty<IObserver<string>>();
    private Subscription? subscription;
    private LiveArgumentLinks? links;

    public LiveValue(ILiveValueOwner owner, LocalizationManager manager)
    {
        this.owner = owner;
        this.manager = manager;
        this.CaptureSynchronizationContext();
    }

    /// <summary>
    /// Gets the object to lock while the owner changes an input.
    /// </summary>
    public object SyncRoot => this;

    /// <summary>
    /// Gets the current text, recomputing it when anything it depends on changed.
    /// </summary>
    public string Value
    {
        get
        {
            var current = Volatile.Read(ref this.snapshot);
            if (current != null && this.IsCurrent(current))
            {
                return current.HasLiveArguments ? this.ComputeWithLiveArguments() : current.Value;
            }

            return this.ComputeCurrent();
        }
    }

    /// <summary>
    /// Gets a value indicating whether the localization invalidated event is subscribed, which it is while something listens.
    /// </summary>
    public bool IsSubscribed
    {
        get
        {
            lock (this)
            {
                return this.subscription != null;
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether there is a listener of any kind.
    /// </summary>
    public bool IsListening
    {
        get
        {
            lock (this)
            {
                return this.propertyChanged != null || this.observers.Length > 0;
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether there is an observer.
    /// </summary>
    public bool HasObservers => Volatile.Read(ref this.observers).Length > 0;

    /// <summary>
    /// Gets the event that tells the live translations with this one as an argument that one of its inputs changed.
    /// </summary>
    public DelegateEvent<LiveArgumentChange> InputChanged => GetOrCreate(ref this.links).Changed;

    /// <summary>
    /// Gets the object in a lazily created field, so that an owner that is never subscribed does not allocate its subscriptions (a measured
    /// one-shot cost). Used by the owners' hand-written <see cref="INotificationOwner.TargetSubscriptions"/>.
    /// </summary>
    /// <typeparam name="T">The type of the object.</typeparam>
    /// <param name="field">The field.</param>
    /// <returns>The object.</returns>
    public static T GetOrCreate<T>(ref T? field)
        where T : class, new()
    {
        var existing = Volatile.Read(ref field);
        if (existing != null)
        {
            return existing;
        }

        var created = new T();
        return Interlocked.CompareExchange(ref field, created, null) ?? created;
    }

    /// <summary>
    /// Adds a <see cref="INotifyPropertyChanged.PropertyChanged"/> handler.
    /// </summary>
    /// <param name="value">The handler.</param>
    public void AddPropertyChanged(PropertyChangedEventHandler? value)
    {
        if (value is null)
        {
            return;
        }

        LiveArgumentFollower? follower;
        lock (this)
        {
            this.propertyChanged = (PropertyChangedEventHandler)Delegate.Combine(this.propertyChanged, value);
            follower = this.UpdateSubscription();
        }

        follower?.OnListenerAdded();
    }

    /// <summary>
    /// Removes a <see cref="INotifyPropertyChanged.PropertyChanged"/> handler.
    /// </summary>
    /// <param name="value">The handler.</param>
    public void RemovePropertyChanged(PropertyChangedEventHandler? value)
    {
        if (value is null)
        {
            return;
        }

        LiveArgumentFollower? follower;
        lock (this)
        {
            this.propertyChanged = (PropertyChangedEventHandler?)Delegate.Remove(this.propertyChanged, value);
            follower = this.UpdateSubscription();
        }

        follower?.OnListenerRemoved();
    }

    /// <summary>
    /// Adds an observer, which gets the current text at once and again after every change.
    /// </summary>
    /// <param name="observer">The observer.</param>
    /// <returns>A token that removes the observer.</returns>
    public IDisposable Subscribe(IObserver<string> observer)
    {
        if (observer is null)
        {
            throw new ArgumentNullException(nameof(observer));
        }

        LiveArgumentFollower? follower;
        lock (this)
        {
            var updated = new IObserver<string>[this.observers.Length + 1];
            this.observers.CopyTo(updated, 0);
            updated[updated.Length - 1] = observer;
            Volatile.Write(ref this.observers, updated);
            follower = this.UpdateSubscription();
        }

        follower?.OnListenerAdded();
        var token = new ObserverToken(this, observer);
        observer.OnNext(this.Value);
        return token;
    }

    /// <summary>
    /// Adds the live texts among the owner's arguments to a list.
    /// </summary>
    /// <param name="liveArguments">The list.</param>
    public void CollectLiveArguments(List<ILocalized> liveArguments)
    {
        lock (this)
        {
            foreach (var argument in this.owner.FormatArguments)
            {
                if (LiveArgument.IsLive(argument))
                {
                    liveArguments.Add((ILocalized)argument!);
                }
            }
        }
    }

    /// <summary>
    /// Marks the owner's inputs as changed. Called under <see cref="SyncRoot"/>.
    /// </summary>
    /// <param name="isLiveTextReplaced">Whether an argument that is, or was, a live text was set.</param>
    public void InvalidateContent(bool isLiveTextReplaced)
    {
        Volatile.Write(ref this.contentVersion, this.contentVersion + 1);
        if (isLiveTextReplaced && this.subscription != null)
        {
            this.GetFollower();
        }
    }

    /// <summary>
    /// Raises <see cref="INotifyPropertyChanged.PropertyChanged"/> for a changed input and for the value, and pushes the value to the
    /// observers, on the calling thread; then the live translations with this one as an argument do the same, also when a listener of this one
    /// throws. Used by the owner's setters.
    /// </summary>
    /// <param name="inputChangedEventArgs">The event arguments for the changed input, or <see langword="null"/> when only the value is announced.</param>
    /// <param name="isLiveTextReplaced">Whether an argument that is, or was, a live text was set.</param>
    public void NotifyInputChanged(PropertyChangedEventArgs? inputChangedEventArgs, bool isLiveTextReplaced)
    {
        var links = Volatile.Read(ref this.links);
        if (links is null)
        {
            this.Notify(this.Value, inputChangedEventArgs);
            return;
        }

        LiveReading.Current.Restart();
        Exception? thrown = null;
        try
        {
            var follower = links.Follower;
            if (follower is null)
            {
                this.Notify(this.Value, inputChangedEventArgs);
            }
            else
            {
                if (isLiveTextReplaced)
                {
                    follower.OnArgumentsReplaced();
                }

                var value = follower.BeginAnnouncement(out var number);
                this.Notify(value, inputChangedEventArgs);
                follower.PushIfSuperseded(number, value, null);
            }
        }
        catch (Exception exception)
        {
            thrown = exception;
        }

        links.RaiseChanged(isLiveTextReplaced, thrown);
    }

    /// <summary>
    /// Notifies every listener of the value. With a collector, the exceptions of the listeners are collected so that one failing listener does
    /// not stop the others; without one they surface like any exception in a binding update.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="errors">Collects the exceptions, or <see langword="null"/>.</param>
    public void Notify(string value, ErrorCollector? errors)
    {
        var handlers = Volatile.Read(ref this.propertyChanged);
        if (handlers != null)
        {
            if (errors is null)
            {
                handlers(this.owner, TextChangedEventArgs);
            }
            else
            {
                try
                {
                    handlers(this.owner, TextChangedEventArgs);
                }
                catch (Exception exception)
                {
                    errors.Add(exception);
                }
            }
        }

        this.Push(value, errors);
    }

    /// <summary>
    /// Pushes the value to the observers only, with the exceptions as in <see cref="Notify(string, ErrorCollector?)"/>.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="errors">Collects the exceptions, or <see langword="null"/>.</param>
    public void Push(string value, ErrorCollector? errors)
    {
        foreach (var observer in Volatile.Read(ref this.observers))
        {
            if (errors is null)
            {
                observer.OnNext(value);
                continue;
            }

            try
            {
                observer.OnNext(value);
            }
            catch (Exception exception)
            {
                errors.Add(exception);
            }
        }
    }

    /// <summary>
    /// Determines whether a change can be delivered inline: when no context was captured, on the context itself, or on the thread the context
    /// was captured on under a context of the same type, since WPF installs a new context instance for each dispatcher operation.
    /// </summary>
    /// <param name="context">The context to post to otherwise.</param>
    /// <returns><see langword="true"/> if it can be delivered inline; otherwise, <see langword="false"/>.</returns>
    public bool IsOnContext([NotNullWhen(false)] out SynchronizationContext? context)
    {
        context = this.synchronizationContext;
        if (context is null)
        {
            return true;
        }

        var current = SynchronizationContext.Current;
        if (ReferenceEquals(current, context))
        {
            return true;
        }

        return current != null && Environment.CurrentManagedThreadId == this.synchronizationContextThreadId && current.GetType() == context.GetType();
    }

    /// <summary>
    /// Collects an exception that a listener threw while a localization change was delivered, or traces it when the change has no collector.
    /// </summary>
    /// <param name="invalidated">The change.</param>
    /// <param name="exception">The exception.</param>
    public static void Report(LocalizationInvalidated invalidated, Exception exception)
    {
        if (invalidated.Errors != null)
        {
            invalidated.Errors.Add(exception);
        }
        else
        {
            Trace.TraceError($"Sundew.GetText: a listener threw while a localization change was delivered: {exception}");
        }
    }

    private void Notify(string value, PropertyChangedEventArgs? inputChangedEventArgs)
    {
        if (inputChangedEventArgs != null)
        {
            Volatile.Read(ref this.propertyChanged)?.Invoke(this.owner, inputChangedEventArgs);
        }

        this.Notify(value, (ErrorCollector?)null);
    }

    private void CaptureSynchronizationContext()
    {
        var current = SynchronizationContext.Current;
        if (current != null)
        {
            this.synchronizationContext = current;
            this.synchronizationContextThreadId = Environment.CurrentManagedThreadId;
        }
    }

    /// <summary>
    /// Computes the value under the lock, with <see cref="LocalizationManager.CatalogLoadFailed"/> postponed until the lock is released.
    /// A subscriber of that event may change the culture or register catalogs, which refreshes this value with a nested read; the value
    /// computed before is then out of date, so it is computed again rather than returned to a binding that would keep showing it.
    /// </summary>
    private string ComputeCurrent()
    {
        for (var attempt = 1; ; attempt++)
        {
            string? value;
            CatalogRegistry.DeferLoadFailed();
            try
            {
                lock (this)
                {
                    value = this.Recompute();
                }
            }
            finally
            {
                CatalogRegistry.EndDeferLoadFailed();
            }

            if (value is null)
            {
                return this.ComputeWithLiveArguments();
            }

            // A bounded number of attempts: changes made by other threads deliver their own notification, so they need no loop.
            var current = Volatile.Read(ref this.snapshot);
            if (current is null || attempt == MaximumAttempts)
            {
                return value;
            }

            if (this.IsCurrent(current))
            {
                return current.Value;
            }
        }
    }

    /// <summary>
    /// Computes the value unless it is current. Called under the lock.
    /// </summary>
    /// <returns>The value, or <see langword="null"/> when an argument is a live text, which is not read under the lock.</returns>
    private string? Recompute()
    {
        var state = this.manager.State;
        var catalogVersion = CatalogRegistry.Version;
        var current = this.snapshot;

        // The arguments are those of the snapshot unless an input was set, so a language change does not look at them again.
        if (current != null && current.ContentVersion == this.contentVersion ? current.HasLiveArguments : LiveArgument.IsAnyLive(this.owner.FormatArguments))
        {
            return null;
        }

        if (current != null && current.IsCurrent(state.Version, catalogVersion, this.contentVersion))
        {
            return current.Value;
        }

        var value = this.owner.Compute(state, null);
        Volatile.Write(ref this.snapshot, new Snapshot(value, state.Version, catalogVersion, this.contentVersion));
        return value;
    }

    private bool IsCurrent(Snapshot snapshot)
    {
        return snapshot.IsCurrent(this.manager.State.Version, CatalogRegistry.Version, Volatile.Read(ref this.contentVersion));
    }

    /// <summary>
    /// Gets the value of an owner with live texts among its arguments: the snapshot when they all have the text it was computed with, or
    /// else a new one. As in <see cref="ComputeCurrent"/>, a change made meanwhile makes it start again.
    /// </summary>
    private string ComputeWithLiveArguments()
    {
        var reading = LiveReading.Current;
        for (var attempt = 1; ; attempt++)
        {
            LiveArgumentSnapshot current;
            CatalogRegistry.DeferLoadFailed();
            try
            {
                if (!reading.TryEnter(this))
                {
                    this.TraceCircle();
                    return this.owner.Id;
                }

                bool isComplete;
                bool isInCircle;
                var pass = reading.Pass;
                try
                {
                    current = this.ReadWithLiveArguments(reading);
                }
                finally
                {
                    isComplete = reading.Exit(out isInCircle);
                }

                if (isComplete)
                {
                    // Not when an argument was changed by reading another one: those read before it may be the changed ones.
                    current.Pass = isInCircle || reading.Pass != pass ? 0 : pass;
                    if (!ReferenceEquals(Volatile.Read(ref this.snapshot), current))
                    {
                        Volatile.Write(ref this.snapshot, current);
                    }
                }
            }
            finally
            {
                CatalogRegistry.EndDeferLoadFailed();
            }

            if (attempt == MaximumAttempts || this.IsCurrent(current))
            {
                return current.Value;
            }

            reading.Restart();
        }
    }

    private LiveArgumentSnapshot ReadWithLiveArguments(LiveReading reading)
    {
        if (Volatile.Read(ref this.snapshot) is LiveArgumentSnapshot existing && this.IsCurrent(existing)
            && (existing.Pass == reading.Pass || LiveArgument.AreCurrent(existing.LiveArguments)))
        {
            return existing;
        }

        var state = this.manager.State;
        var catalogVersion = CatalogRegistry.Version;
        object?[] arguments;
        int contentVersion;
        lock (this)
        {
            arguments = this.owner.FormatArguments.ToArray();
            contentVersion = this.contentVersion;
        }

        var liveArguments = LiveArgument.Read(arguments);
        lock (this)
        {
            // An input set since then makes the content version of the snapshot an old one, so it is computed again.
            return new LiveArgumentSnapshot(this.owner.Compute(state, arguments), state.Version, catalogVersion, contentVersion, liveArguments);
        }
    }

    private void TraceCircle()
    {
        if (!TracedCircles.TryGetValue(this, out _))
        {
            TracedCircles.AddOrUpdate(this, TracedCircles);
            Trace.TraceWarning($"Sundew.GetText: the live text \"{this.owner.Id}\" is an argument of itself, directly or through other live texts, or is nested too deeply, so its msgid is shown there.");
        }
    }

    /// <summary>
    /// Subscribes to the manager while something listens. Called under the lock.
    /// </summary>
    /// <returns>The follower of the live texts among the arguments, to tell about the listener after the lock is released, or <see langword="null"/> when there is none.</returns>
    private LiveArgumentFollower? UpdateSubscription()
    {
        var listening = this.propertyChanged != null || this.observers.Length > 0;
        if (listening && this.subscription is null)
        {
            if (this.synchronizationContext is null)
            {
                // Nothing was captured at creation; the first listener, usually a binding, attaches on the UI thread.
                this.CaptureSynchronizationContext();
            }

            this.subscription = this.manager.LiveValues.Subscribe(this.OnLocalizationInvalidated, this.owner);
            if (LiveArgument.IsAnyLive(this.owner.FormatArguments))
            {
                return this.GetFollower();
            }
        }
        else if (!listening && this.subscription != null)
        {
            this.subscription.Unsubscribe();
            this.subscription = null;
        }

        return Volatile.Read(ref this.links)?.Follower;
    }

    /// <summary>
    /// Gets the follower of the live texts among the arguments. Called under the lock.
    /// </summary>
    private LiveArgumentFollower GetFollower()
    {
        var links = GetOrCreate(ref this.links);
        return links.Follower ??= new LiveArgumentFollower(this, this.owner, this.manager);
    }

    private void RemoveObserver(IObserver<string> observer)
    {
        LiveArgumentFollower? follower;
        lock (this)
        {
            var index = Array.IndexOf(this.observers, observer);
            if (index < 0)
            {
                return;
            }

            var updated = new IObserver<string>[this.observers.Length - 1];
            Array.Copy(this.observers, 0, updated, 0, index);
            Array.Copy(this.observers, index + 1, updated, index, updated.Length - index);
            Volatile.Write(ref this.observers, updated);
            follower = this.UpdateSubscription();
        }

        follower?.OnListenerRemoved();
    }

    private ValueTask OnLocalizationInvalidated(LocalizationInvalidated invalidated, Subscription subscription, CancellationToken cancellationToken)
    {
        // The handler never lets an exception out, because the event stops at the first handler that throws and every live value must be refreshed.
        try
        {
            if (this.IsOnContext(out var context))
            {
                this.Refresh(invalidated.Errors);
            }
            else
            {
                context.Post(static state => ((LiveValue)state!).Refresh(null), this);
            }
        }
        catch (Exception exception)
        {
            Report(invalidated, exception);
        }

        return default;
    }

    /// <summary>
    /// Recomputes the value and notifies every listener, with the exceptions as in <see cref="Notify(string, ErrorCollector?)"/>.
    /// </summary>
    private void Refresh(ErrorCollector? errors)
    {
        var follower = Volatile.Read(ref this.links)?.Follower;
        if (follower is null)
        {
            this.Notify(this.Value, errors);
        }
        else
        {
            follower.AnnounceLocalization(true, errors);
        }
    }

    private class Snapshot
    {
        public Snapshot(string value, int languageVersion, int catalogVersion, int contentVersion)
            : this(value, languageVersion, catalogVersion, contentVersion, false)
        {
        }

        protected Snapshot(string value, int languageVersion, int catalogVersion, int contentVersion, bool hasLiveArguments)
        {
            this.Value = value;
            this.LanguageVersion = languageVersion;
            this.CatalogVersion = catalogVersion;
            this.ContentVersion = contentVersion;
            this.HasLiveArguments = hasLiveArguments;
        }

        public string Value { get; }

        /// <summary>
        /// Gets a value indicating whether an argument is a live text, so that the versions do not tell whether the value is current.
        /// </summary>
        public bool HasLiveArguments { get; }

        public int LanguageVersion { get; }

        public int CatalogVersion { get; }

        public int ContentVersion { get; }

        public bool IsCurrent(int languageVersion, int catalogVersion, int contentVersion)
        {
            return this.LanguageVersion == languageVersion && this.CatalogVersion == catalogVersion && this.ContentVersion == contentVersion;
        }
    }

    private sealed class LiveArgumentSnapshot : Snapshot
    {
        private long pass;

        public LiveArgumentSnapshot(string value, int languageVersion, int catalogVersion, int contentVersion, LiveArgument[] liveArguments)
            : base(value, languageVersion, catalogVersion, contentVersion, true)
        {
            this.LiveArguments = liveArguments;
        }

        public LiveArgument[] LiveArguments { get; }

        /// <summary>
        /// Gets or sets the <see cref="LiveReading.Pass"/> in which the live texts were last compared, or 0 when they are always compared.
        /// </summary>
        public long Pass
        {
            get => Volatile.Read(ref this.pass);
            set => Volatile.Write(ref this.pass, value);
        }
    }

    private sealed class ObserverToken : IDisposable
    {
        private LiveValue? liveValue;
        private IObserver<string>? observer;

        public ObserverToken(LiveValue liveValue, IObserver<string> observer)
        {
            this.liveValue = liveValue;
            this.observer = observer;
        }

        public void Dispose()
        {
            var liveValue = Interlocked.Exchange(ref this.liveValue, null);
            var observer = Interlocked.Exchange(ref this.observer, null);
            if (liveValue != null && observer != null)
            {
                liveValue.RemoveObserver(observer);
            }
        }
    }
}
