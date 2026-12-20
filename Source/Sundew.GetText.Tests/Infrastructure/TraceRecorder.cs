// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TraceRecorder.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Infrastructure;

using System;
using System.Collections.Generic;
using System.Diagnostics;

/// <summary>
/// Records the trace messages that contain a filter, which should be unique to the test, so that tests running in parallel do not see
/// each other's messages. Removes itself from <see cref="Trace.Listeners"/> when disposed.
/// </summary>
public sealed class TraceRecorder : TraceListener
{
    private readonly string filter;
    private readonly List<string> messages = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="TraceRecorder"/> class and adds it to <see cref="Trace.Listeners"/>.
    /// </summary>
    /// <param name="filter">The text a message must contain to be recorded.</param>
    public TraceRecorder(string filter)
    {
        this.filter = filter;
        Trace.Listeners.Add(this);
    }

    /// <summary>
    /// Gets the recorded messages.
    /// </summary>
    public IReadOnlyList<string> Messages
    {
        get
        {
            lock (this.messages)
            {
                return this.messages.ToArray();
            }
        }
    }

    /// <inheritdoc/>
    public override void TraceEvent(TraceEventCache? eventCache, string source, TraceEventType eventType, int id, string? message)
    {
        this.Record(message);
    }

    /// <inheritdoc/>
    public override void TraceEvent(TraceEventCache? eventCache, string source, TraceEventType eventType, int id, string? format, params object?[]? args)
    {
        this.Record(args is null || format is null ? format : string.Format(System.Globalization.CultureInfo.InvariantCulture, format, args));
    }

    /// <inheritdoc/>
    public override void Write(string? message)
    {
    }

    /// <inheritdoc/>
    public override void WriteLine(string? message)
    {
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        Trace.Listeners.Remove(this);
        base.Dispose(disposing);
    }

    private void Record(string? message)
    {
        if (message != null && message.Contains(this.filter, StringComparison.Ordinal))
        {
            lock (this.messages)
            {
                this.messages.Add(message);
            }
        }
    }
}
