// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveArgumentLinks.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Runtime.ExceptionServices;
using System.Threading;
using Sundew.Base.Notifications;

/// <summary>
/// What a live translation has in addition when it has a live text as an argument or is one. The others do without it.
/// </summary>
internal sealed class LiveArgumentLinks
{
    private DelegateEvent<LiveArgumentChange>? changed;
    private LiveArgumentFollower? follower;

    /// <summary>
    /// Gets the event that tells the live translations with this one as an argument, directly or through others, that one of its inputs
    /// changed. It does not keep them alive.
    /// </summary>
    public DelegateEvent<LiveArgumentChange> Changed
    {
        get
        {
            var existing = Volatile.Read(ref this.changed);
            if (existing != null)
            {
                return existing;
            }

            var created = new DelegateEvent<LiveArgumentChange>();
            return Interlocked.CompareExchange(ref this.changed, created, null) ?? created;
        }
    }

    /// <summary>
    /// Gets or sets the follower of the live texts among the arguments, or <see langword="null"/> while there never was such an argument and
    /// a listener at the same time. Set under the lock of the <see cref="LiveValue"/>.
    /// </summary>
    public LiveArgumentFollower? Follower
    {
        get => Volatile.Read(ref this.follower);
        set => Volatile.Write(ref this.follower, value);
    }

    /// <summary>
    /// Raises <see cref="Changed"/> if anything ever subscribed to it, and then throws the exceptions of all listeners.
    /// </summary>
    /// <param name="areArgumentsReplaced">Whether a live text among the arguments was set or replaced.</param>
    /// <param name="exception">The exception that a listener of the live translation itself threw, or <see langword="null"/>.</param>
    public void RaiseChanged(bool areArgumentsReplaced, Exception? exception)
    {
        var existing = Volatile.Read(ref this.changed);
        if (existing is null)
        {
            if (exception != null)
            {
                ExceptionDispatchInfo.Capture(exception).Throw();
            }

            return;
        }

        var change = new LiveArgumentChange(false, areArgumentsReplaced);
        if (exception != null)
        {
            change.Errors.Add(exception);
        }

        existing.Raise(change);
        change.Errors.ThrowIfAny();
    }
}
