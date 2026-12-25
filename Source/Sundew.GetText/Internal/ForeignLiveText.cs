// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ForeignLiveText.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Sundew.Base.Notifications;

/// <summary>
/// Follows a live text that is a class of the application (it implements <see cref="ILocalized"/> itself) for the live translations that
/// have it as an argument. Its <see cref="INotifyPropertyChanged.PropertyChanged"/> event keeps its handlers alive, so it gets one handler
/// for all the translations, which does not keep them alive.
/// </summary>
/// <remarks>
/// The handler is removed with the last follower, or, when the followers were collected, the next time the live text raises. The accessors of
/// the event are the application's code, so they are never called under a lock.
/// </remarks>
internal sealed class ForeignLiveText
{
    private static readonly ConditionalWeakTable<ILocalized, ForeignLiveText> All = new ConditionalWeakTable<ILocalized, ForeignLiveText>();
    private static readonly ConditionalWeakTable<ILocalized, ForeignLiveText>.CreateValueCallback Create = static source => new ForeignLiveText(source);
    private readonly ILocalized source;
    private readonly PropertyChangedEventHandler handler;
    private readonly DelegateEvent<LiveArgumentChange> changed = new DelegateEvent<LiveArgumentChange>();
    private readonly object gate = new object();
    private int followers;
    private int followersVersion;
    private int attached;

    private ForeignLiveText(ILocalized source)
    {
        this.source = source;
        this.handler = this.OnPropertyChanged;
    }

    /// <summary>
    /// Gets the one instance for a live text, which lives as long as the live text.
    /// </summary>
    /// <param name="source">The live text.</param>
    /// <returns>The instance.</returns>
    public static ForeignLiveText For(ILocalized source)
    {
        return All.GetValue(source, Create);
    }

    /// <summary>
    /// Adds a follower. Call <see cref="Attach"/> afterwards, outside every lock.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="owner">The owner that keeps the subscription alive.</param>
    /// <returns>The subscription. Call <see cref="Unfollow"/> before it is unsubscribed.</returns>
    public Subscription Follow(Func<LiveArgumentChange, Subscription, CancellationToken, ValueTask> handler, INotificationOwner owner)
    {
        // Subscribed before it is counted: a raise in between that reaches nobody would else take the followers for collected and forget this one.
        var subscription = this.changed.Subscribe(handler, owner);
        lock (this.gate)
        {
            this.followers++;
            this.followersVersion++;
        }

        return subscription;
    }

    /// <summary>
    /// Removes a follower. Call <see cref="Detach"/> afterwards, outside every lock.
    /// </summary>
    public void Unfollow()
    {
        lock (this.gate)
        {
            this.followers--;
            this.followersVersion++;
        }
    }

    /// <summary>
    /// Adds the handler to the live text if it has followers and not yet a handler. Two threads may both add it, which only tells the
    /// followers twice: each addition is counted, and <see cref="Detach"/> removes them all.
    /// </summary>
    public void Attach()
    {
        lock (this.gate)
        {
            if (this.attached > 0 || this.followers == 0)
            {
                return;
            }
        }

        this.source.PropertyChanged += this.handler;
        lock (this.gate)
        {
            this.attached++;
        }

        // The last follower may have left before there was a handler to remove.
        this.Detach();
    }

    /// <summary>
    /// Removes the handler from the live text if it has no follower.
    /// </summary>
    public void Detach()
    {
        int count;
        lock (this.gate)
        {
            if (this.followers > 0)
            {
                return;
            }

            count = this.attached;
            this.attached = 0;
        }

        for (var i = 0; i < count; i++)
        {
            this.source.PropertyChanged -= this.handler;
        }
    }

    private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Only the text: a live text also announces its inputs, then its text.
        if (!string.IsNullOrEmpty(e.PropertyName) && e.PropertyName != nameof(ILocalized.Text))
        {
            return;
        }

        int version;
        lock (this.gate)
        {
            version = this.followersVersion;
        }

        LiveReading.Current.Restart();
        var change = new LiveArgumentChange(true, false);
        this.changed.Raise(change);
        if (change.Deliveries == 0)
        {
            lock (this.gate)
            {
                if (this.followersVersion != version)
                {
                    return;
                }

                // Every follower was collected, which removes none of them.
                this.followers = 0;
            }

            this.Detach();
        }

        change.Errors.ThrowIfAny();
    }
}
