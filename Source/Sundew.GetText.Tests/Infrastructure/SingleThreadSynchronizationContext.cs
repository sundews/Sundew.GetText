// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SingleThreadSynchronizationContext.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Infrastructure;

using System;
using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using System.Threading;

/// <summary>
/// A UI-like synchronization context: one pump thread that runs the posted callbacks in order.
/// </summary>
public sealed class SingleThreadSynchronizationContext : SynchronizationContext, IDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private readonly BlockingCollection<(SendOrPostCallback Callback, object? State)> queue = new();
    private readonly Thread thread;
    private int postCount;

    /// <summary>
    /// Initializes a new instance of the <see cref="SingleThreadSynchronizationContext"/> class and starts its thread.
    /// </summary>
    public SingleThreadSynchronizationContext()
    {
        this.thread = new Thread(this.Pump) { IsBackground = true, Name = "UI" };
        this.thread.Start();
    }

    /// <summary>
    /// Gets the managed thread id of the pump thread.
    /// </summary>
    public int ManagedThreadId => this.thread.ManagedThreadId;

    /// <summary>
    /// Gets the number of callbacks posted so far.
    /// </summary>
    public int PostCount => Volatile.Read(ref this.postCount);

    /// <inheritdoc/>
    public override void Post(SendOrPostCallback d, object? state)
    {
        Interlocked.Increment(ref this.postCount);
        this.queue.Add((d, state));
    }

    /// <summary>
    /// Runs a function on the pump thread and waits for it, at most 10 seconds.
    /// </summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="function">The function.</param>
    /// <param name="step">The name of the step, for the timeout message.</param>
    /// <returns>The result.</returns>
    public T Run<T>(Func<T> function, string step)
    {
        T result = default!;
        ExceptionDispatchInfo? failure = null;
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
                    failure = ExceptionDispatchInfo.Capture(exception);
                }
                finally
                {
                    done.Set();
                }
            },
            null);
        if (!done.Wait(Timeout))
        {
            throw new TimeoutException($"The step '{step}' did not finish on the synchronization context within {Timeout.TotalSeconds} s.");
        }

        failure?.Throw();
        return result;
    }

    /// <summary>
    /// Runs an action on the pump thread and waits for it, at most 10 seconds.
    /// </summary>
    /// <param name="action">The action.</param>
    /// <param name="step">The name of the step, for the timeout message.</param>
    public void Run(Action action, string step)
    {
        this.Run(
            () =>
            {
                action();
                return true;
            },
            step);
    }

    /// <summary>
    /// Waits until every callback posted before this call has run, at most 10 seconds.
    /// </summary>
    /// <param name="step">The name of the step, for the timeout message.</param>
    public void Drain(string step)
    {
        this.Run(() => { }, step);
    }

    /// <summary>
    /// Stops the pump thread.
    /// </summary>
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
