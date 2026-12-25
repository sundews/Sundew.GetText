// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AwaitingErrorCollector.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// The <see cref="ErrorCollector"/> of a change whose caller awaits the listeners: it also takes the listeners that did not complete
/// synchronously, and collects the exceptions they throw later.
/// </summary>
/// <remarks>
/// Listeners are added only on the thread that delivers the change, before <see cref="CompleteAsync"/> is called there.
/// </remarks>
internal sealed class AwaitingErrorCollector : ErrorCollector
{
    private List<Task>? listeners;

    /// <summary>
    /// Adds a listener that has not completed yet.
    /// </summary>
    /// <param name="listener">The rest of the listener.</param>
    public void Add(ValueTask listener)
    {
        this.listeners ??= new List<Task>();
        this.listeners.Add(this.ObserveAsync(listener));
    }

    /// <summary>
    /// Waits for the added listeners and then throws as <see cref="ErrorCollector.ThrowIfAny"/> does.
    /// </summary>
    /// <returns>A task that fails with the collected exceptions.</returns>
    public async Task CompleteAsync()
    {
        if (this.listeners != null)
        {
            await Task.WhenAll(this.listeners).ConfigureAwait(false);
        }

        this.ThrowIfAny();
    }

    private async Task ObserveAsync(ValueTask listener)
    {
        try
        {
            await listener.ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            this.Add(exception);
        }
    }
}
