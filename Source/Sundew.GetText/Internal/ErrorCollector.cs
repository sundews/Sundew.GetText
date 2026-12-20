// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ErrorCollector.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.ExceptionServices;

/// <summary>
/// Collects the exceptions thrown by listeners while a localization change is delivered, so that one failing listener does not stop the others.
/// </summary>
internal sealed class ErrorCollector
{
    private readonly object gate = new object();
    private List<Exception>? errors;

    /// <summary>
    /// Gets the number of collected exceptions.
    /// </summary>
    public int Count
    {
        get
        {
            lock (this.gate)
            {
                return this.errors?.Count ?? 0;
            }
        }
    }

    /// <summary>
    /// Traces an exception thrown by a listener and collects it.
    /// </summary>
    /// <param name="exception">The exception.</param>
    public void Add(Exception exception)
    {
        Trace.TraceError($"Sundew.GetText: a listener threw while a localization change was delivered: {exception}");
        lock (this.gate)
        {
            this.errors ??= new List<Exception>();
            this.errors.Add(exception);
        }
    }

    /// <summary>
    /// Rethrows a single collected exception with its original stack trace, or throws an <see cref="AggregateException"/> with all of them.
    /// </summary>
    public void ThrowIfAny()
    {
        Exception[] collected;
        lock (this.gate)
        {
            if (this.errors is null || this.errors.Count == 0)
            {
                return;
            }

            collected = this.errors.ToArray();
        }

        if (collected.Length == 1)
        {
            ExceptionDispatchInfo.Capture(collected[0]).Throw();
        }

        throw new AggregateException(collected);
    }
}
