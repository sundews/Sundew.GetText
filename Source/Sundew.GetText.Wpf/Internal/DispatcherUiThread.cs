// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DispatcherUiThread.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Windows.Threading;

/// <summary>
/// A WPF UI thread: the Dispatcher of the thread that created the XAML, which may be one of several UI threads.
/// </summary>
internal sealed class DispatcherUiThread : IUiThread
{
    private readonly Dispatcher dispatcher;

    /// <summary>
    /// Initializes a new instance of the <see cref="DispatcherUiThread"/> class.
    /// </summary>
    /// <param name="dispatcher">The dispatcher.</param>
    public DispatcherUiThread(Dispatcher dispatcher)
    {
        this.dispatcher = dispatcher;
    }

    /// <inheritdoc/>
    public bool CheckAccess()
    {
        return this.dispatcher.CheckAccess();
    }

    /// <inheritdoc/>
    public bool Post(Action action)
    {
        if (this.dispatcher.HasShutdownStarted)
        {
            return false;
        }

        // A post to a thread that never runs its Dispatcher waits in its queue and runs when the thread starts its loop.
        this.dispatcher.BeginInvoke(DispatcherPriority.DataBind, action);
        return true;
    }
}
