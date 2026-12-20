// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveSubscription.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;
using Sundew.Base.Notifications;

/// <summary>
/// Refreshes a XAML translation when its manager's <see cref="LocalizationManager.LocalizationInvalidated"/> is raised (a language change
/// or a late catalog load), on the UI thread it was created on.
/// </summary>
/// <remarks>
/// The manager reaches the handler only through the subscription, which this object owns: whoever holds this object (a translation target
/// held by its element, or a binding source held by its binding) keeps it live, and nothing in the manager keeps them alive.
/// </remarks>
internal sealed class LiveSubscription : INotificationOwner
{
    private readonly Subscriptions subscriptions = new Subscriptions();
    private readonly Action refresh;
    private readonly DispatcherQueue? dispatcherQueue;
    private int queued;

    /// <summary>
    /// Initializes a new instance of the <see cref="LiveSubscription"/> class and subscribes.
    /// </summary>
    /// <param name="manager">The manager.</param>
    /// <param name="refresh">Refreshes the translation, on the UI thread.</param>
    public LiveSubscription(LocalizationManager manager, Action refresh)
    {
        this.refresh = refresh;
        this.dispatcherQueue = GetDispatcherQueue();
        manager.LocalizationInvalidated.Subscribe(this.OnLocalizationInvalidated, this);
    }

    /// <inheritdoc/>
    Subscriptions INotificationOwner.TargetSubscriptions => this.subscriptions;

    /// <summary>
    /// Stops refreshing.
    /// </summary>
    public void Unsubscribe()
    {
        this.subscriptions.UnsubscribeAll();
    }

    private static DispatcherQueue? GetDispatcherQueue()
    {
        try
        {
            return DispatcherQueue.GetForCurrentThread();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return null;
        }
    }

    private ValueTask OnLocalizationInvalidated(LocalizationInvalidated invalidated, Subscription subscription, CancellationToken cancellationToken)
    {
        if (this.dispatcherQueue is null || this.dispatcherQueue.HasThreadAccess)
        {
            this.Refresh();
            return default;
        }

        // A change raised on another thread is applied on the UI thread; changes that arrive before it runs are applied once.
        if (Interlocked.Exchange(ref this.queued, 1) == 0 && !this.dispatcherQueue.TryEnqueue(this.RefreshQueued))
        {
            Volatile.Write(ref this.queued, 0);
            Trace.TraceWarning("Sundew.GetText: a language change could not be posted to the UI thread (its dispatcher queue is shut down).");
        }

        return default;
    }

    private void RefreshQueued()
    {
        Volatile.Write(ref this.queued, 0);
        this.Refresh();
    }

    private void Refresh()
    {
        try
        {
            this.refresh();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Trace.TraceWarning($"Sundew.GetText: refreshing a XAML translation threw {exception.GetType().Name}: {exception.Message}");
        }
    }
}
