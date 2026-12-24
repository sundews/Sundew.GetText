// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IUiThread.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;

/// <summary>
/// The UI thread a language signal raises its change on, and the live texts an element follows are checked on: a WPF Dispatcher, or
/// Avalonia's UI thread.
/// </summary>
internal interface IUiThread
{
    /// <summary>
    /// Determines whether the calling thread is the UI thread.
    /// </summary>
    /// <returns><see langword="true"/> on the UI thread.</returns>
    bool CheckAccess();

    /// <summary>
    /// Posts an action to the UI thread.
    /// </summary>
    /// <param name="action">The action.</param>
    /// <returns><see langword="false"/> when the UI thread has shut down, so the action never runs.</returns>
    bool Post(Action action);
}
