// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SingleThreadSynchronizationContext.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Development.AotTester;

using System;
using System.Collections.Concurrent;
using System.Threading;

/// <summary>
/// A UI-like synchronization context: one pump thread that runs the posted callbacks in order.
/// </summary>
public sealed class SingleThreadSynchronizationContext : SynchronizationContext, IDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private readonly BlockingCollection<(SendOrPostCallback Callback, object? State)> queue = new();
    private readonly Thread thread;

    public SingleThreadSynchronizationContext()
    {
        this.thread = new Thread(this.Pump) { IsBackground = true, Name = "UI" };
        this.thread.Start();
    }

    public int ManagedThreadId => this.thread.ManagedThreadId;

    public override void Post(SendOrPostCallback d, object? state)
    {
        this.queue.Add((d, state));
    }

    public T Run<T>(Func<T> function)
    {
        T result = default!;
        Exception? failure = null;
        using var done = new ManualResetEventSlim();
        this.Post(
            _ =>
            {
                try
                {
                    result = function();
                }
                catch (Exception exception)
                {
                    failure = exception;
                }
                finally
                {
                    done.Set();
                }
            },
            null);
        if (!done.Wait(Timeout))
        {
            throw new TimeoutException($"The synchronization context did not run the callback within {Timeout.TotalSeconds} s.");
        }

        if (failure != null)
        {
            throw new InvalidOperationException("The callback failed.", failure);
        }

        return result;
    }

    public void Dispose()
    {
        this.queue.CompleteAdding();
        this.thread.Join(Timeout);
        this.queue.Dispose();
    }

    private void Pump()
    {
        SetSynchronizationContext(this);
        foreach (var (callback, state) in this.queue.GetConsumingEnumerable())
        {
            callback(state);
        }
    }
}
