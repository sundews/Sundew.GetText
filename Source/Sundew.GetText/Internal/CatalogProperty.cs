// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogProperty.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.Threading;

/// <summary>
/// A property of a <see cref="LocalizationManager"/> that is computed from the registered catalogs: when it is read, and again after the
/// registrations changed. It tells whether a value that was read is out of date. Without a read it costs nothing.
/// </summary>
/// <typeparam name="T">The type of the property.</typeparam>
internal sealed class CatalogProperty<T>
    where T : notnull
{
    private readonly object gate = new object();
    private readonly Func<List<CatalogLoadFailed>, T> compute;
    private readonly Func<T, T, bool> equals;
    private State? current;
    private State? announced;
    private bool isRead;
    private bool isAhead;

    /// <summary>
    /// Initializes a new instance of the <see cref="CatalogProperty{T}"/> class.
    /// </summary>
    /// <param name="compute">Computes the value and adds the sources that failed; called without a lock, and by several threads at once when they read at the same time.</param>
    /// <param name="equals">Compares two values; the older instance is kept while they are equal.</param>
    public CatalogProperty(Func<List<CatalogLoadFailed>, T> compute, Func<T, T, bool> equals)
    {
        this.compute = compute;
        this.equals = equals;
    }

    /// <summary>
    /// Gets the value for the current registrations.
    /// </summary>
    /// <returns>The value.</returns>
    public T Get()
    {
        if (!Volatile.Read(ref this.isRead))
        {
            Volatile.Write(ref this.isRead, true);

            // Pairs with the barrier in CatalogRegistry.NotifyManagers: either a change made concurrently sees that the property is read, or the
            // version below is that of the change.
            Interlocked.MemoryBarrier();
        }

        this.GetCurrent();
        lock (this.gate)
        {
            // The newest one: a change that was announced meanwhile is not announced to the caller again.
            var state = this.current!;
            this.isAhead |= !ReferenceEquals(state, this.announced) && !this.equals(state.Value, this.announced!.Value);
            return state.Value;
        }
    }

    /// <summary>
    /// Computes the value after the registrations changed, if the property was read before.
    /// </summary>
    /// <returns><see langword="true"/> if the change must be announced.</returns>
    public bool Update()
    {
        if (!Volatile.Read(ref this.isRead))
        {
            return false;
        }

        var state = this.GetCurrent();
        lock (this.gate)
        {
            // Another thread may have announced a later change already.
            if (this.announced!.Version - state.Version > 0)
            {
                return false;
            }

            // After a read of a value that was never announced, a change back to the announced one is news too.
            var isChanged = this.isAhead || !this.equals(this.announced.Value, state.Value);
            this.isAhead = false;
            this.announced = state;
            return isChanged;
        }
    }

    private State GetCurrent()
    {
        // Read before the registrations: a change in between only makes the value be computed again.
        var version = CatalogRegistry.Version;
        var state = Volatile.Read(ref this.current);
        if (state != null && state.Version == version)
        {
            return state;
        }

        var failures = new List<CatalogLoadFailed>();
        var value = this.compute(failures);
        lock (this.gate)
        {
            state = this.current;
            if (state is null || version - state.Version > 0)
            {
                state = new State(version, state != null && this.equals(state.Value, value) ? state.Value : value);
                Volatile.Write(ref this.current, state);
            }

            // What the first reader gets is what a change is compared with.
            this.announced ??= state;
        }

        // After the value is stored, so that a subscriber that reads the property gets it.
        CatalogRegistry.RaiseLoadFailed(failures);
        return state;
    }

    private sealed class State
    {
        public State(int version, T value)
        {
            this.Version = version;
            this.Value = value;
        }

        public int Version { get; }

        public T Value { get; }
    }
}
