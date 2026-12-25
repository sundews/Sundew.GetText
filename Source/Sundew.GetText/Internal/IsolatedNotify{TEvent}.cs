// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IsolatedNotify{TEvent}.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Sundew.Base.Notifications;

/// <summary>
/// A public event over a <see cref="DelegateEvent{TEvent}"/> that subscribes each handler wrapped, so that an exception it throws is
/// collected (or traced, when the event has no collector) instead of stopping the subscribers after it.
/// </summary>
/// <typeparam name="TEvent">The event type.</typeparam>
internal sealed class IsolatedNotify<TEvent> : INotify<TEvent>
    where TEvent : class
{
    private readonly DelegateEvent<TEvent> inner;
    private readonly Func<TEvent, ErrorCollector?> getErrors;
    private readonly string eventName;

    /// <summary>
    /// Initializes a new instance of the <see cref="IsolatedNotify{TEvent}"/> class.
    /// </summary>
    /// <param name="inner">The event the handlers are subscribed to.</param>
    /// <param name="getErrors">Gets the collector of an event, or <see langword="null"/> when its exceptions are only traced.</param>
    /// <param name="eventName">The name of the event, for the trace.</param>
    public IsolatedNotify(DelegateEvent<TEvent> inner, Func<TEvent, ErrorCollector?> getErrors, string eventName)
    {
        this.inner = inner;
        this.getErrors = getErrors;
        this.eventName = eventName;
    }

    /// <inheritdoc/>
    public Subscription Subscribe(Func<TEvent, Subscription, CancellationToken, ValueTask> handler, INotificationOwner notificationOwner)
    {
        if (handler is null)
        {
            throw new ArgumentNullException(nameof(handler));
        }

        return this.inner.Subscribe((@event, subscription, cancellationToken) => this.Invoke(handler, @event, subscription, cancellationToken), notificationOwner);
    }

    private ValueTask Invoke(Func<TEvent, Subscription, CancellationToken, ValueTask> handler, TEvent @event, Subscription subscription, CancellationToken cancellationToken)
    {
        var errors = this.getErrors(@event);
        ValueTask task;
        try
        {
            task = handler(@event, subscription, cancellationToken);
        }
        catch (Exception exception)
        {
            this.Report(errors, exception);
            return default;
        }

        if (task.IsCompleted)
        {
            try
            {
                task.GetAwaiter().GetResult();
            }
            catch (Exception exception)
            {
                this.Report(errors, exception);
            }

            return default;
        }

        // The task is never returned: DelegateEvent.Raise blocks the raising thread until it completes, which deadlocks a UI thread whose
        // subscriber continues on it, and RaiseAsync starts the subscribers after it later and on another thread.
        if (errors is AwaitingErrorCollector awaiting)
        {
            awaiting.Add(task);
        }
        else
        {
            // The rest of the subscriber runs on its own, and an exception it throws later is traced: the raise is over by then.
            _ = this.ObserveAsync(task);
        }

        return default;
    }

    private async Task ObserveAsync(ValueTask task)
    {
        try
        {
            await task.ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            this.Report(null, exception);
        }
    }

    private void Report(ErrorCollector? errors, Exception exception)
    {
        if (errors != null)
        {
            errors.Add(exception);
        }
        else
        {
            Trace.TraceError($"Sundew.GetText: a {this.eventName} subscriber threw: {exception}");
        }
    }
}
