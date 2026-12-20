// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationNotifier.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using Sundew.Base.Notifications;

/// <summary>
/// Raises <see cref="PropertyChanged"/> on the UI thread each time a manager's texts are invalidated: at once on the UI thread, else
/// posted, at most one post pending however often the language changes on other threads.
/// </summary>
/// <remarks>
/// The manager holds the subscription weakly (decision 9), so the notifier lives only as long as the bindings that use it.
/// </remarks>
internal abstract class LocalizationNotifier : INotifyPropertyChanged, INotificationOwner
{
    private readonly Subscriptions subscriptions = new Subscriptions();
    private readonly IUiThread uiThread;
    private readonly PropertyChangedEventArgs changedEventArgs;
    private readonly Action raise;
    private int version;
    private int posted;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizationNotifier"/> class.
    /// </summary>
    /// <param name="uiThread">The UI thread to raise the change on.</param>
    /// <param name="changedEventArgs">The event arguments of the property that changes.</param>
    protected LocalizationNotifier(IUiThread uiThread, PropertyChangedEventArgs changedEventArgs)
    {
        this.uiThread = uiThread;
        this.changedEventArgs = changedEventArgs;
        this.raise = this.RaisePosted;
    }

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Gets the number of times the manager's texts were invalidated.
    /// </summary>
    public int Version => Volatile.Read(ref this.version);

    /// <inheritdoc/>
    Subscriptions INotificationOwner.TargetSubscriptions => this.subscriptions;

    /// <summary>
    /// Subscribes to the manager's invalidations; called at the end of the derived constructor, because a language change on another
    /// thread may raise at once.
    /// </summary>
    /// <param name="manager">The manager.</param>
    protected void Listen(LocalizationManager manager)
    {
        manager.LocalizationInvalidated.Subscribe(this.OnLocalizationInvalidated, this);
    }

    /// <summary>
    /// Raises <see cref="PropertyChanged"/> on the UI thread.
    /// </summary>
    protected virtual void Raise()
    {
        this.PropertyChanged?.Invoke(this, this.changedEventArgs);
    }

    private ValueTask OnLocalizationInvalidated(LocalizationInvalidated invalidated, Subscription subscription, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref this.version);
        if (this.uiThread.CheckAccess())
        {
            this.Raise();
        }
        else if (Interlocked.Exchange(ref this.posted, 1) == 0 && !this.uiThread.Post(this.raise))
        {
            Volatile.Write(ref this.posted, 0);
        }

        return default;
    }

    private void RaisePosted()
    {
        Volatile.Write(ref this.posted, 0);
        this.Raise();
    }
}
