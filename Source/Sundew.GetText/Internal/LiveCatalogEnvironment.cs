// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveCatalogEnvironment.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Sundew.GetText.Loaders;

/// <summary>
/// What <see cref="LiveCatalogs"/> needs of the machine: files, folder changes and time. Tests replace it to decide when each happens.
/// </summary>
internal class LiveCatalogEnvironment
{
    /// <summary>
    /// Gets the environment that uses the file system and real time.
    /// </summary>
    public static LiveCatalogEnvironment Default { get; } = new LiveCatalogEnvironment();

    /// <summary>
    /// Gets a value indicating whether the platform can watch folders at all, asked before the first one is watched.
    /// </summary>
    public virtual bool CanWatch { get; } = !IsPlatform("BROWSER") && !IsPlatform("WASI") && !IsPlatform("IOS") && !IsPlatform("TVOS");

    /// <summary>
    /// Reads a file that another program may have open.
    /// </summary>
    /// <param name="path">The full path.</param>
    /// <returns>The content.</returns>
    public virtual byte[] ReadFile(string path)
    {
        return PoLoader.ReadFile(path);
    }

    /// <summary>
    /// Watches a folder for changes of .po files and for new subfolders.
    /// </summary>
    /// <param name="folder">The full path.</param>
    /// <param name="includesSubfolders">Whether to watch its subfolders too.</param>
    /// <param name="changed">Called for each change, on any thread.</param>
    /// <param name="failed">Called when changes were missed or the folder is no longer watched, on any thread, and maybe before the method returns.</param>
    /// <returns>The watcher, which stops when it is disposed.</returns>
    public virtual IDisposable Watch(string folder, bool includesSubfolders, Action changed, Action failed)
    {
        return StartWatcher(folder, includesSubfolders, NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size, IsRelevant, changed, failed);
    }

    /// <summary>
    /// Watches whether a subfolder is created, deleted or renamed. A watcher of the subfolder itself does not tell: it follows a renamed folder to
    /// its new name, and ends without a word on some platforms when the folder is deleted.
    /// </summary>
    /// <param name="folder">The full path of the folder that contains it.</param>
    /// <param name="subfolder">The name of the subfolder, which may not exist.</param>
    /// <param name="changed">Called for each change, on any thread.</param>
    /// <param name="failed">Called when changes were missed or the folder is no longer watched, on any thread, and maybe before the method returns.</param>
    /// <returns>The watcher, which stops when it is disposed.</returns>
    public virtual IDisposable WatchSubfolder(string folder, string subfolder, Action changed, Action failed)
    {
        bool IsSubfolder(FileSystemEventArgs change)
        {
            return IsName(change.Name) || (change is RenamedEventArgs renamed && IsName(renamed.OldName));
        }

        bool IsName(string? name)
        {
            return string.Equals(name, subfolder, StringComparison.OrdinalIgnoreCase);
        }

        return StartWatcher(folder, false, NotifyFilters.DirectoryName, IsSubfolder, changed, failed);
    }

    /// <summary>
    /// Creates a timer that is not started.
    /// </summary>
    /// <param name="callback">Called on another thread each time the timer runs out.</param>
    /// <returns>The timer.</returns>
    public virtual LiveCatalogTimer CreateTimer(Action callback)
    {
        return new ThreadingTimer(callback);
    }

    private static FileSystemWatcher StartWatcher(string folder, bool includesSubfolders, NotifyFilters filters, Func<FileSystemEventArgs, bool> isRelevant, Action changed, Action failed)
    {
        var watcher = new FileSystemWatcher(folder)
        {
            IncludeSubdirectories = includesSubfolders,
            NotifyFilter = filters,
        };
        try
        {
            void OnChanged(object sender, FileSystemEventArgs e)
            {
                if (isRelevant(e))
                {
                    changed();
                }
            }

            watcher.Changed += OnChanged;
            watcher.Created += OnChanged;
            watcher.Deleted += OnChanged;
            watcher.Renamed += OnChanged;
            watcher.Error += (_, _) => failed();
            watcher.EnableRaisingEvents = true;
            return watcher;
        }
        catch
        {
            watcher.Dispose();
            throw;
        }
    }

    private static bool IsPlatform(string name)
    {
        return RuntimeInformation.IsOSPlatform(OSPlatform.Create(name));
    }

    private static bool IsRelevant(FileSystemEventArgs change)
    {
        // An editor may save by renaming a temporary file to the .po, or the .po to a backup first.
        if (CatalogResources.IsPo(change.FullPath) || (change is RenamedEventArgs renamed && CatalogResources.IsPo(renamed.OldFullPath)))
        {
            return true;
        }

        // A folder that is moved here or restored brings its files without an event for each. A build that writes below the folder raises many
        // changes, so only what can be the folder of a culture, or the LC_MESSAGES in one, counts.
        return change.ChangeType != WatcherChangeTypes.Changed
            && change.Name != null
            && (IsFolderInUse(change.Name) || (change is RenamedEventArgs { OldName: { } oldName } && IsFolderInUse(oldName)));
    }

    private static bool IsFolderInUse(string name)
    {
        return name.Contains(Path.DirectorySeparatorChar)
            ? string.Equals(Path.GetFileName(name), CatalogResources.MessagesFolder, StringComparison.OrdinalIgnoreCase)
            : Path.GetExtension(name).Length == 0;
    }

    private sealed class ThreadingTimer : LiveCatalogTimer
    {
        private readonly Timer timer;

        public ThreadingTimer(Action callback)
        {
            this.timer = new Timer(static state => ((Action)state!)(), callback, Timeout.Infinite, Timeout.Infinite);
        }

        public override void Start(TimeSpan delay)
        {
            this.timer.Change(delay, Timeout.InfiniteTimeSpan);
        }

        public override void Dispose()
        {
            this.timer.Dispose();
        }
    }
}
