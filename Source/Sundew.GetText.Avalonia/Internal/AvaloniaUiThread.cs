// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AvaloniaUiThread.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using Avalonia.Threading;

/// <summary>
/// Avalonia's UI thread.
/// </summary>
internal sealed class AvaloniaUiThread : IUiThread
{
    private AvaloniaUiThread()
    {
    }

    /// <summary>
    /// Gets the UI thread.
    /// </summary>
    public static AvaloniaUiThread Instance { get; } = new AvaloniaUiThread();

    /// <inheritdoc/>
    public bool CheckAccess()
    {
        return Dispatcher.UIThread.CheckAccess();
    }

    /// <inheritdoc/>
    public bool Post(Action action)
    {
        Dispatcher.UIThread.Post(action, DispatcherPriority.Normal);
        return true;
    }
}
