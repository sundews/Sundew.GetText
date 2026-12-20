// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveValue.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Sundew.Base.Notifications;

/// <summary>
/// The machinery every live translation shares: the value is computed lazily and kept as a versioned snapshot, the manager's
/// <see cref="LocalizationManager.LocalizationInvalidated"/> event is subscribed only while something listens, and changes are
/// delivered on the captured <see cref="SynchronizationContext"/>.
/// </summary>
/// <remarks>
/// Reading <see cref="Value"/> is always correct: it recomputes when the language, the registered catalogs or the owner's inputs changed
/// since the snapshot. Notifications only tell listeners to read again. The lock is this instance, which is never exposed.
/// </remarks>
internal sealed class LiveValue
{
    private const int MaximumAttempts = 4;
    private static readonly PropertyChangedEventArgs ValueChangedEventArgs = new PropertyChangedEventArgs("Value");
    private readonly ILiveValueOwner owner;
    private readonly LocalizationManager manager;
    private Snapshot? snapshot;
    private int contentVersion;
    private SynchronizationContext? synchronizationContext;
    private int synchronizationContextThreadId;
    private PropertyChangedEventHandler? propertyChanged;
    private IObserver<string>[] observers = Array.Empty<IObserver<string>>();
    private Subscription? subscription;
    private Func<LocalizationInvalidated, Subscription, CancellationToken, ValueTask>? handler;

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
            if (current != null && current.IsCurrent(this.manager.State.Version, CatalogRegistry.Version, Volatile.Read(ref this.contentVersion)))
            {
                return current.Value;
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
    /// Gets the subscriptions in a lazily created field, so that an owner that is never subscribed does not allocate them (the one-shot
    /// cost measured in phase 1). Used by the owners' hand-written <see cref="INotificationOwner.TargetSubscriptions"/>.
    /// </summary>
    /// <param name="field">The owner's field.</param>
    /// <returns>The subscriptions.</returns>
    public static Subscriptions GetOrCreate(ref Subscriptions? field)
    {
        var existing = Volatile.Read(ref field);
        if (existing != null)
        {
            return existing;
        }

        var created = new Subscriptions();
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

        lock (this)
        {
            this.propertyChanged = (PropertyChangedEventHandler)Delegate.Combine(this.propertyChanged, value);
            this.UpdateSubscription();
        }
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

        lock (this)
        {
            this.propertyChanged = (PropertyChangedEventHandler?)Delegate.Remove(this.propertyChanged, value);
            this.UpdateSubscription();
        }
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

        lock (this)
        {
            var updated = new IObserver<string>[this.observers.Length + 1];
            this.observers.CopyTo(updated, 0);
            updated[updated.Length - 1] = observer;
            Volatile.Write(ref this.observers, updated);
            this.UpdateSubscription();
        }

        var token = new ObserverToken(this, observer);
        observer.OnNext(this.Value);
        return token;
    }

    /// <summary>
    /// Marks the owner's inputs as changed. Called under <see cref="SyncRoot"/>.
    /// </summary>
    public void InvalidateContent()
    {
        Volatile.Write(ref this.contentVersion, this.contentVersion + 1);
    }

    /// <summary>
    /// Raises <see cref="INotifyPropertyChanged.PropertyChanged"/> for a changed input and for the value, and pushes the value to the
    /// observers, on the calling thread. Used by the owner's setters.
    /// </summary>
    /// <param name="inputChangedEventArgs">The event arguments for the changed input, or <see langword="null"/> when only the value is announced.</param>
    public void NotifyInputChanged(PropertyChangedEventArgs? inputChangedEventArgs)
    {
        var value = this.Value;
        var handlers = Volatile.Read(ref this.propertyChanged);
        if (handlers != null)
        {
            if (inputChangedEventArgs != null)
            {
                handlers(this.owner, inputChangedEventArgs);
            }

            handlers(this.owner, ValueChangedEventArgs);
        }

        foreach (var observer in Volatile.Read(ref this.observers))
        {
            observer.OnNext(value);
        }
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
            string value;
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

            // A bounded number of attempts: changes made by other threads deliver their own notification, so they need no loop.
            var current = Volatile.Read(ref this.snapshot);
            if (current is null || attempt == MaximumAttempts)
            {
                return value;
            }

            if (current.IsCurrent(this.manager.State.Version, CatalogRegistry.Version, Volatile.Read(ref this.contentVersion)))
            {
                return current.Value;
            }
        }
    }

    private string Recompute()
    {
        var state = this.manager.State;
        var catalogVersion = CatalogRegistry.Version;
        var current = this.snapshot;
        if (current != null && current.IsCurrent(state.Version, catalogVersion, this.contentVersion))
        {
            return current.Value;
        }

        var value = this.owner.Compute(state);
        Volatile.Write(ref this.snapshot, new Snapshot(value, state.Version, catalogVersion, this.contentVersion));
        return value;
    }

    private void UpdateSubscription()
    {
        var listening = this.propertyChanged != null || this.observers.Length > 0;
        if (listening && this.subscription is null)
        {
            if (this.synchronizationContext is null)
            {
                // Nothing was captured at creation; the first listener, usually a binding, attaches on the UI thread.
                this.CaptureSynchronizationContext();
            }

            this.handler ??= this.OnLocalizationInvalidated;
            this.subscription = this.manager.LiveValues.Subscribe(this.handler, this.owner);
        }
        else if (!listening && this.subscription != null)
        {
            this.subscription.Unsubscribe();
            this.subscription = null;
        }
    }

    private void RemoveObserver(IObserver<string> observer)
    {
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
            this.UpdateSubscription();
        }
    }

    private ValueTask OnLocalizationInvalidated(LocalizationInvalidated invalidated, Subscription subscription, CancellationToken cancellationToken)
    {
        // The handler never lets an exception out, because the event stops at the first handler that throws and every live value must be refreshed.
        try
        {
            var context = this.synchronizationContext;
            if (context is null || this.IsOnContext(context))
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
            if (invalidated.Errors != null)
            {
                invalidated.Errors.Add(exception);
            }
            else
            {
                Trace.TraceError($"Sundew.GetText: a listener threw while a localization change was delivered: {exception}");
            }
        }

        return default;
    }

    /// <summary>
    /// Determines whether a change can be delivered inline: on the context itself, or on the thread the context was captured on under a
    /// context of the same type, since WPF installs a new context instance for each dispatcher operation.
    /// </summary>
    private bool IsOnContext(SynchronizationContext context)
    {
        var current = SynchronizationContext.Current;
        if (ReferenceEquals(current, context))
        {
            return true;
        }

        return current != null && Environment.CurrentManagedThreadId == this.synchronizationContextThreadId && current.GetType() == context.GetType();
    }

    /// <summary>
    /// Recomputes the value and notifies every listener. With a collector, the exceptions of the listeners are collected so that one
    /// failing listener does not stop the others; without one (a posted refresh) they surface like any exception in a binding update.
    /// </summary>
    private void Refresh(ErrorCollector? errors)
    {
        var value = this.Value;
        var handlers = Volatile.Read(ref this.propertyChanged);
        if (handlers != null)
        {
            if (errors is null)
            {
                handlers(this.owner, ValueChangedEventArgs);
            }
            else
            {
                try
                {
                    handlers(this.owner, ValueChangedEventArgs);
                }
                catch (Exception exception)
                {
                    errors.Add(exception);
                }
            }
        }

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

    private sealed class Snapshot
    {
        public Snapshot(string value, int languageVersion, int catalogVersion, int contentVersion)
        {
            this.Value = value;
            this.LanguageVersion = languageVersion;
            this.CatalogVersion = catalogVersion;
            this.ContentVersion = contentVersion;
        }

        public string Value { get; }

        public int LanguageVersion { get; }

        public int CatalogVersion { get; }

        public int ContentVersion { get; }

        public bool IsCurrent(int languageVersion, int catalogVersion, int contentVersion)
        {
            return this.LanguageVersion == languageVersion && this.CatalogVersion == catalogVersion && this.ContentVersion == contentVersion;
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
