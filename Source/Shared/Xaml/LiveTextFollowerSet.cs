// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveTextFollowerSet.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

/// <summary>
/// The followers of one element on WPF and Avalonia, one per usage (by its converter: a Style setter's converter serves many elements, and
/// two usages on one element have two converters). When a followed live text changes, the element's signal is bumped on the UI thread, so
/// its MultiBindings translate again.
/// </summary>
/// <remarks>
/// <para>
/// The element holds the set (in a weak table keyed by the element), so the set lives exactly as long as the element. All but the change
/// callback run on the UI thread.
/// </para>
/// <para>
/// A bump translates every such MultiBinding of the element again at once, and each converter follows again what it showed. A usage that
/// was not translated again by the bump no longer exists on the element (its Style changed, its binding was cleared or replaced): it is
/// dropped, so it no longer bumps the element or keeps its live texts alive.
/// </para>
/// </remarks>
internal sealed class LiveTextFollowerSet
{
    private readonly IUiThread uiThread;
    private readonly Action bump;
    private readonly Action changed;
    private readonly Action checkPosted;
    private readonly Action recheck;
    private readonly List<Usage> followers = new List<Usage>(1);
    private int generation;
    private int posted;
    private bool recheckPosted;

    /// <summary>
    /// Initializes a new instance of the <see cref="LiveTextFollowerSet"/> class.
    /// </summary>
    /// <param name="uiThread">The element's UI thread.</param>
    /// <param name="bump">Bumps the element's signal, so its MultiBindings translate again; called on the UI thread.</param>
    public LiveTextFollowerSet(IUiThread uiThread, Action bump)
    {
        this.uiThread = uiThread;
        this.bump = bump;
        this.changed = this.OnChanged;
        this.checkPosted = this.CheckPosted;
        this.recheck = this.Recheck;
    }

    /// <summary>
    /// Gets the number of usages that follow a live text.
    /// </summary>
    public int Count => this.followers.Count;

    /// <summary>
    /// Follows the live texts a usage showed, replacing what it showed before; a usage that shows none is removed.
    /// </summary>
    /// <param name="usage">The usage (its converter).</param>
    /// <param name="shown">The live texts the usage showed, or <see langword="null"/>.</param>
    public void Follow(object usage, LiveTextCollector? shown)
    {
        var index = this.IndexOf(usage);
        if (shown is null || shown.Count == 0)
        {
            if (index >= 0)
            {
                this.followers[index].Follower.Clear();
                this.followers.RemoveAt(index);
            }

            return;
        }

        Usage entry;
        if (index >= 0)
        {
            entry = this.followers[index];
        }
        else
        {
            entry = new Usage(usage, new LiveTextFollower(this.changed));
            this.followers.Add(entry);
        }

        entry.Generation = this.generation;
        entry.Follower.Follow(shown);
    }

    /// <summary>
    /// Checks the followed live texts on the UI thread and bumps the signal when one has another text than the one shown. A usage whose
    /// manager changed its language since it was translated waits for its language signal, which translates it anyway: a live text of
    /// the same manager is refreshed before that signal, and bumping for it would translate the usage twice. The wait is a posted check,
    /// which bumps the signal if the usage still shows an old text, so a change is never dropped. While a language change made on another
    /// thread has not reached the UI thread, a change of a live text's values waits too, so the element shows it one dispatcher pass late.
    /// The check usually runs after the signal; if it runs first, it translates the usage, and the signal translates it again.
    /// </summary>
    public void CheckAndBump()
    {
        this.CheckAndBump(true);
    }

    private void CheckAndBump(bool waitForLanguageChange)
    {
        // Decided before the bump: the bump translates again at once, which changes the followers.
        var hasChanged = false;
        var waits = false;
        foreach (var entry in this.followers)
        {
            if (!entry.Follower.HasChanged())
            {
                continue;
            }

            if (waitForLanguageChange && entry.Follower.IsLanguageChangePending)
            {
                waits = true;
                continue;
            }

            hasChanged = true;
            break;
        }

        if (!hasChanged)
        {
            if (waits)
            {
                this.PostRecheck();
            }

            return;
        }

        // Usages followed during the bump (or during a nested one) get this generation or a later one.
        var bumpGeneration = ++this.generation;
        try
        {
            this.bump();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Trace.TraceWarning($"Sundew.GetText: updating an element after a live text changed threw {exception.GetType().Name}: {exception.Message}");
            return;
        }

        for (var index = this.followers.Count - 1; index >= 0; index--)
        {
            var entry = this.followers[index];
            if (entry.Generation < bumpGeneration)
            {
                entry.Follower.Clear();
                this.followers.RemoveAt(index);
            }
        }
    }

    private int IndexOf(object usage)
    {
        for (var index = 0; index < this.followers.Count; index++)
        {
            if (ReferenceEquals(this.followers[index].Key, usage))
            {
                return index;
            }
        }

        return -1;
    }

    private void OnChanged()
    {
        if (this.uiThread.CheckAccess())
        {
            this.CheckAndBump();
        }
        else if (Interlocked.Exchange(ref this.posted, 1) == 0 && !this.uiThread.Post(this.checkPosted))
        {
            // The UI thread has shut down: nothing to update.
            Volatile.Write(ref this.posted, 0);
        }
    }

    private void CheckPosted()
    {
        Volatile.Write(ref this.posted, 0);
        this.CheckAndBump();
    }

    private void PostRecheck()
    {
        // UI thread only: one recheck pending at a time.
        if (this.recheckPosted)
        {
            return;
        }

        this.recheckPosted = true;
        if (!this.uiThread.Post(this.recheck))
        {
            // The UI thread has shut down: nothing to update.
            this.recheckPosted = false;
        }
    }

    private void Recheck()
    {
        // Usually after the language signal: a usage it translated shows the current texts; one it did not is bumped now. If this runs
        // first, the usage is bumped now, and the signal translates it again.
        this.recheckPosted = false;
        this.CheckAndBump(false);
    }

    /// <summary>
    /// The follower of one usage, and the generation of the last bump at which the usage was translated.
    /// </summary>
    private sealed class Usage
    {
        public Usage(object key, LiveTextFollower follower)
        {
            this.Key = key;
            this.Follower = follower;
        }

        public object Key { get; }

        public LiveTextFollower Follower { get; }

        public int Generation { get; set; }
    }
}
