// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ManualEnvironment.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Live;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sundew.GetText.Internal;

/// <summary>
/// An environment in which the test says when a folder changed and when the time is up. The files are real.
/// </summary>
internal sealed class ManualEnvironment : LiveCatalogEnvironment
{
    private Action? callback;

    /// <summary>
    /// Gets the watchers that were created, in order.
    /// </summary>
    public List<Watcher> Watchers { get; } = new();

    /// <summary>
    /// Gets the watchers of the folders above, which tell when a watched folder is replaced, in the order they were created.
    /// </summary>
    public List<Watcher> ParentWatchers { get; } = new();

    /// <summary>
    /// Gets the one of <see cref="ParentWatchers"/> that runs.
    /// </summary>
    public Watcher ActiveParentWatcher => this.ParentWatchers.Single(x => !x.IsDisposed);

    /// <summary>
    /// Gets the watchers that run.
    /// </summary>
    public IReadOnlyList<Watcher> ActiveWatchers => this.Watchers.Where(x => !x.IsDisposed).ToList();

    /// <summary>
    /// Gets the delay the timer was started with, or <see langword="null"/> when it does not run.
    /// </summary>
    public TimeSpan? Delay { get; private set; }

    /// <summary>
    /// Gets or sets a value indicating whether every file is locked by another program.
    /// </summary>
    public bool IsLocked { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the platform says that it can watch folders.
    /// </summary>
    public bool IsWatchingPromised { get; set; } = true;

    /// <inheritdoc/>
    public override bool CanWatch => this.IsWatchingPromised;

    /// <summary>
    /// Gets or sets a value indicating whether folders cannot be watched.
    /// </summary>
    public bool IsWatchingUnsupported { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a watcher reports a failure while it is started, as for a folder of the Windows Subsystem for Linux.
    /// </summary>
    public bool IsFailingAtStart { get; set; }

    /// <summary>
    /// Reports a change to every watcher.
    /// </summary>
    public void RaiseChanged()
    {
        foreach (var watcher in this.ActiveWatchers)
        {
            watcher.Changed();
        }
    }

    /// <summary>
    /// Lets the timer run out.
    /// </summary>
    /// <returns><see langword="true"/> if it was running.</returns>
    public bool RunTimer()
    {
        if (this.Delay is null)
        {
            return false;
        }

        this.Delay = null;
        this.callback!();
        return true;
    }

    /// <summary>
    /// Reports a change and lets the timer run out.
    /// </summary>
    public void Change()
    {
        this.RaiseChanged();
        this.RunTimer();
    }

    /// <inheritdoc/>
    public override byte[] ReadFile(string path)
    {
        return this.IsLocked ? throw new IOException("locked: " + path) : base.ReadFile(path);
    }

    /// <inheritdoc/>
    public override IDisposable Watch(string folder, bool includesSubfolders, Action changed, Action failed)
    {
        if (this.IsWatchingUnsupported)
        {
            throw new PlatformNotSupportedException("no watching of " + folder);
        }

        return this.Watch(this.Watchers, new Watcher(folder, includesSubfolders, changed, failed));
    }

    /// <inheritdoc/>
    public override IDisposable WatchSubfolder(string folder, string subfolder, Action changed, Action failed)
    {
        if (this.IsWatchingUnsupported)
        {
            throw new PlatformNotSupportedException("no watching of " + folder);
        }

        return this.Watch(this.ParentWatchers, new Watcher(Path.Combine(folder, subfolder), false, changed, failed));
    }

    /// <inheritdoc/>
    public override LiveCatalogTimer CreateTimer(Action callback)
    {
        this.callback = callback;
        return new ManualTimer(this);
    }

    private Watcher Watch(List<Watcher> watchers, Watcher watcher)
    {
        watchers.Add(watcher);
        if (this.IsFailingAtStart)
        {
            watcher.Failed();
        }

        return watcher;
    }

    /// <summary>
    /// A watched folder.
    /// </summary>
    internal sealed class Watcher : IDisposable
    {
        public Watcher(string folder, bool includesSubfolders, Action changed, Action failed)
        {
            this.Folder = folder;
            this.IncludesSubfolders = includesSubfolders;
            this.Changed = changed;
            this.Failed = failed;
        }

        public string Folder { get; }

        public bool IncludesSubfolders { get; }

        public Action Changed { get; }

        public Action Failed { get; }

        public bool IsDisposed { get; private set; }

        public void Dispose()
        {
            this.IsDisposed = true;
        }
    }

    private sealed class ManualTimer : LiveCatalogTimer
    {
        private readonly ManualEnvironment environment;

        public ManualTimer(ManualEnvironment environment)
        {
            this.environment = environment;
        }

        public override void Start(TimeSpan delay)
        {
            this.environment.Delay = delay;
        }

        public override void Dispose()
        {
            this.environment.Delay = null;
        }
    }
}
