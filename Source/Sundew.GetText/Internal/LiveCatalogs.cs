// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveCatalogs.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Sundew.GetText.Loaders;

/// <summary>
/// The catalogs of one domain, read from the .po files an assembly was built from instead of the ones embedded in it, and read again when
/// the files change. Only for an assembly whose build embedded where its files lie (<see cref="CatalogLocations"/>), on the machine they lie on.
/// </summary>
/// <remarks>
/// <para>
/// A file that cannot be read keeps the texts read last, or else the embedded ones, and is reported once for each content. A file that is locked
/// or empty is being saved, so it is tried again for a while first.
/// </para>
/// <para>
/// The lock guards the state and is never held while anything outside is called: failures and the refresh of the live translations come after it.
/// </para>
/// </remarks>
internal sealed class LiveCatalogs : IDisposable
{
    /// <summary>The time without a change after which files are read again; editors write a file in several steps.</summary>
    public static readonly TimeSpan SettleTime = TimeSpan.FromMilliseconds(100);

    /// <summary>The time after which a file that is locked or empty, or a folder that is gone, is tried again.</summary>
    public static readonly TimeSpan RetryTime = TimeSpan.FromMilliseconds(200);

    /// <summary>How many times it is tried again.</summary>
    public const int MaximumRetries = 25;

    private const string SwitchName = "Sundew.GetText.LiveCatalogs";
    private readonly object gate = new object();
    private readonly string domain;
    private readonly EmbeddedCatalogSource source;
    private readonly CatalogLocations locations;
    private readonly IReadOnlyList<CatalogFolder> folders;
    private readonly LiveCatalogEnvironment environment;
    private readonly Action<bool>? changed;
    private readonly Dictionary<string, CultureCatalog> cultures = new Dictionary<string, CultureCatalog>(StringComparer.OrdinalIgnoreCase);
    private WatchedFolder[]? watchedFolders;
    private LiveCatalogTimer? timer;
    private CatalogMode mode;
    private bool isModeChanged;
    private IReadOnlyCollection<string>? cultureNames;
    private int retries;
    private bool isDisposed;

    private LiveCatalogs(string domain, EmbeddedCatalogSource source, CatalogLocations locations, IReadOnlyList<CatalogFolder> folders, LiveCatalogEnvironment environment, Action<bool>? changed)
    {
        this.domain = domain;
        this.source = source;
        this.locations = locations;
        this.folders = folders;
        this.environment = environment;
        this.changed = changed;
        this.mode = changed != null && environment.CanWatch ? CatalogMode.LivePo : CatalogMode.Po;
    }

    private enum ReadResult
    {
        Unchanged,
        Changed,
        Busy,
    }

    /// <summary>
    /// Gets a value indicating whether catalogs may be read from their .po files. The AppContext switch <c>Sundew.GetText.LiveCatalogs</c> turns it
    /// off; an application that is trimmed or compiled ahead of time with the switch off does not contain the code (see ILLink.Substitutions.xml).
    /// </summary>
    public static bool IsSupported => !AppContext.TryGetSwitch(SwitchName, out var isEnabled) || isEnabled;

    /// <summary>
    /// Gets how the catalogs are used: <see cref="CatalogMode.LivePo"/> as long as changes of the files are followed, which is assumed until the
    /// first watcher is started.
    /// </summary>
    public CatalogMode Mode
    {
        get
        {
            lock (this.gate)
            {
                return this.mode;
            }
        }
    }

    /// <summary>
    /// Creates the live catalogs of a source.
    /// </summary>
    /// <param name="domain">The domain.</param>
    /// <param name="source">The source.</param>
    /// <param name="changed">Called on another thread with <see langword="true"/> when a catalog that was loaded has other texts, and with
    /// <see langword="false"/> when only the languages or the <see cref="Mode"/> changed; <see langword="null"/> to not watch the files.</param>
    /// <returns>The catalogs, or <see langword="null"/> when the assembly does not say where its files lie, or they are not on this machine.</returns>
    public static LiveCatalogs? TryCreate(string domain, EmbeddedCatalogSource source, Action<bool>? changed)
    {
        try
        {
            var locations = source.ReadLocations();
            if (locations is null)
            {
                return null;
            }

            var folders = CatalogFolder.Find(locations, domain);
            return folders.Count == 0 ? null : new LiveCatalogs(domain, source, locations, folders, source.Environment, changed);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Trace.TraceWarning($"Sundew.GetText: the embedded catalogs of {source} are used, because their .po files were not found: {exception}");
            return null;
        }
    }

    /// <summary>
    /// Gets the catalog of a culture and starts to watch the files when it is the first one.
    /// </summary>
    /// <param name="cultureName">The culture name.</param>
    /// <param name="failures">Receives the failure when the file is malformed.</param>
    /// <returns>The catalog, or <see langword="null"/>.</returns>
    public Catalog? TryLoad(string cultureName, List<CatalogLoadFailed> failures)
    {
        var log = new Log();
        Catalog? catalog;
        lock (this.gate)
        {
            if (this.isDisposed)
            {
                // The source was removed or its assembly is being unloaded.
                catalog = this.LoadEmbedded(cultureName, CatalogResources.Find(this.source.GetResourceNames(), this.domain, cultureName, log.Warnings), log);
            }
            else
            {
                // Watched before the file is read, so that no change falls between the two.
                this.StartWatching(log);
                if (!this.cultures.TryGetValue(cultureName, out var culture))
                {
                    // Only the first time: from then on the timer reads it, so that every change is followed by a refresh.
                    culture = new CultureCatalog(cultureName);
                    this.cultures.Add(cultureName, culture);
                    if (this.Read(culture, this.FindNames(log, out _), log, false) == ReadResult.Busy)
                    {
                        this.Retry();
                    }
                }

                catalog = culture.Catalog;
            }
        }

        log.Write();
        failures.AddRange(log.Failures);
        return catalog;
    }

    /// <summary>
    /// Gets the names of the cultures that have a catalog, and starts to watch the files, so that a language that is added is reported.
    /// No catalog is read.
    /// </summary>
    /// <returns>The culture names.</returns>
    public IReadOnlyCollection<string> GetCultureNames()
    {
        var log = new Log();
        IReadOnlyCollection<string> names;
        lock (this.gate)
        {
            if (this.isDisposed)
            {
                names = CatalogResources.GetCultureNames(this.source.GetResourceNames(), this.domain, out _);
            }
            else
            {
                // Only the first time: from then on the timer finds them, so that every change is reported, and a folder that is gone for a moment
                // does not take its languages away.
                this.StartWatching(log);
                this.cultureNames ??= CatalogResources.GetCultureNames(this.FindNames(log, out _).Keys, this.domain, out _);
                names = this.cultureNames;
            }
        }

        log.Write();
        return names;
    }

    /// <summary>
    /// Stops watching. The catalogs come from the assembly from then on.
    /// </summary>
    public void Dispose()
    {
        WatchedFolder[]? watchedFolders;
        lock (this.gate)
        {
            this.isDisposed = true;
            this.mode = CatalogMode.Po;
            this.timer?.Dispose();
            this.timer = null;
            watchedFolders = this.watchedFolders;
            this.watchedFolders = null;
            this.cultures.Clear();
        }

        foreach (var watched in watchedFolders ?? Array.Empty<WatchedFolder>())
        {
            watched.Watcher?.Dispose();
            watched.ParentWatcher?.Dispose();
        }
    }

    /// <summary>
    /// Reads the loaded catalogs again. Called by the timer, on a thread of the thread pool, where an exception would end the process.
    /// </summary>
    private void Check()
    {
        try
        {
            var log = new Log();
            var isChanged = false;
            bool areCulturesOrModeChanged;
            lock (this.gate)
            {
                if (this.isDisposed)
                {
                    return;
                }

                var isLastTry = this.retries >= MaximumRetries;
                var isBusy = !this.EnsureWatching(log, isLastTry);
                var names = this.FindNames(log, out var areAllFound);
                isBusy |= !areAllFound;

                // Not while a folder is gone for a moment: a menu would lose its languages and its selection.
                areCulturesOrModeChanged = (!isBusy || isLastTry) && this.UpdateCultureNames(names.Keys);
                areCulturesOrModeChanged |= this.isModeChanged;
                this.isModeChanged = false;
                foreach (var culture in this.cultures.Values)
                {
                    var result = this.Read(culture, names, log, isLastTry);
                    isChanged |= result == ReadResult.Changed;
                    isBusy |= result == ReadResult.Busy;
                }

                if (isBusy && !isLastTry)
                {
                    this.Retry();
                }
                else
                {
                    this.retries = 0;
                }
            }

            log.Write();
            if (isChanged || areCulturesOrModeChanged)
            {
                this.changed!(isChanged);
            }

            CatalogRegistry.RaiseLoadFailed(log.Failures);
        }
        catch (Exception exception)
        {
            Trace.TraceError($"Sundew.GetText: reading the .po files of the domain '{this.domain}' again failed: {exception}");
        }
    }

    private void OnChanged(WatchedFolder watched)
    {
        lock (this.gate)
        {
            if (!this.isDisposed)
            {
                watched.Failures = 0;
                this.CheckSoon();
            }
        }
    }

    private void OnWatcherFailed(WatchedFolder watched)
    {
        IDisposable? watcher;
        lock (this.gate)
        {
            if (watched.IsStarting)
            {
                // Reported by the watcher while it starts, so it is not kept.
                watched.HasFailedToStart = true;
                return;
            }

            if (this.isDisposed)
            {
                return;
            }

            watcher = watched.Watcher;
            watched.Watcher = null;
            watched.Failures++;
            this.CheckSoon();
        }

        watcher?.Dispose();
    }

    /// <summary>
    /// Watches a folder anew that was created, deleted or renamed, or whose parent folder is no longer watched.
    /// </summary>
    private void OnFolderReplaced(WatchedFolder watched, bool isParentWatched)
    {
        IDisposable? watcher;
        IDisposable? parentWatcher = null;
        lock (this.gate)
        {
            if (watched.IsStarting)
            {
                watched.HasFailedToStart |= !isParentWatched;
                return;
            }

            if (this.isDisposed)
            {
                return;
            }

            watcher = watched.Watcher;
            watched.Watcher = null;
            if (isParentWatched)
            {
                watched.Failures = 0;
                watched.ParentFailures = 0;
            }
            else
            {
                parentWatcher = watched.ParentWatcher;
                watched.ParentWatcher = null;
                watched.ParentFailures++;
            }

            this.CheckSoon();
        }

        watcher?.Dispose();
        parentWatcher?.Dispose();
    }

    private void CheckSoon()
    {
        // Each change starts the time again, so the files are read when the editor is done with them.
        this.retries = 0;
        this.timer!.Start(SettleTime);
    }

    private void Retry()
    {
        this.retries++;
        this.timer?.Start(RetryTime);
    }

    private bool UpdateCultureNames(IReadOnlyCollection<string> names)
    {
        if (this.cultureNames is null)
        {
            return false;
        }

        var updated = CatalogResources.GetCultureNames(names, this.domain, out _);
        var isChanged = !updated.SequenceEqual(this.cultureNames, StringComparer.OrdinalIgnoreCase);
        this.cultureNames = updated;
        return isChanged;
    }

    /// <summary>
    /// Starts the watchers for the first use of a catalog.
    /// </summary>
    private void StartWatching(Log log)
    {
        var areWatched = this.EnsureWatching(log, false);
        if (this.isModeChanged)
        {
            // Reported by the timer: this may run inside a lookup.
            this.timer!.Start(SettleTime);
        }
        else if (!areWatched && this.retries == 0)
        {
            this.Retry();
        }
    }

    /// <summary>
    /// Starts the watchers that do not run.
    /// </summary>
    /// <returns><see langword="true"/> unless a folder is gone, which may come back, as when a branch is checked out.</returns>
    private bool EnsureWatching(Log log, bool isLastTry)
    {
        if (this.changed is null)
        {
            return true;
        }

        this.watchedFolders ??= this.folders.Select(static x => new WatchedFolder(x)).ToArray();
        var areWatched = true;

        // The watchers and the timer would otherwise keep the async locals of the first lookup, such as its manager.
        var restoreFlow = !ExecutionContext.IsFlowSuppressed();
        var flow = restoreFlow ? ExecutionContext.SuppressFlow() : default;
        try
        {
            this.timer ??= this.environment.CreateTimer(this.Check);
            foreach (var watched in this.watchedFolders)
            {
                if (watched.Watcher is null && !watched.IsUnwatchable)
                {
                    // The parent first, so that a folder that is created meanwhile is not missed.
                    this.WatchParent(watched, log);
                    areWatched &= this.Watch(watched, log);
                }
            }
        }
        finally
        {
            if (restoreFlow)
            {
                flow.Undo();
            }
        }

        var currentMode = Array.Exists(this.watchedFolders, static x => x.Watcher != null) ? CatalogMode.LivePo : CatalogMode.Po;
        if (currentMode != this.mode && (areWatched || isLastTry || currentMode == CatalogMode.LivePo))
        {
            this.mode = currentMode;
            this.isModeChanged = true;
        }

        return areWatched;
    }

    /// <summary>
    /// Starts the watcher of a folder.
    /// </summary>
    /// <returns><see langword="false"/> when the folder is gone.</returns>
    private bool Watch(WatchedFolder watched, Log log)
    {
        var path = watched.Folder.Path;
        if (!Directory.Exists(path))
        {
            return false;
        }

        string reason;
        if (watched.Failures > MaximumRetries)
        {
            reason = "watching it failed again and again";
        }
        else
        {
            try
            {
                watched.Watcher = Start(watched, log, () => this.environment.Watch(path, watched.Folder.IncludesSubfolders, () => this.OnChanged(watched), () => this.OnWatcherFailed(watched)));
                if (watched.Watcher != null)
                {
                    return true;
                }

                reason = "the watcher failed when it was started";
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                // The platform cannot watch files, or has too many watchers already.
                reason = exception.Message;
            }

            if (!Directory.Exists(path))
            {
                return false;
            }
        }

        log.Warnings.Add($"Sundew.GetText: changes of the .po files in '{path}' are not followed, because the folder cannot be watched: {reason}");
        watched.IsUnwatchable = true;
        log.Retire(watched.ParentWatcher);
        watched.ParentWatcher = null;
        return true;
    }

    /// <summary>
    /// Starts to watch for the folder to be created, deleted or renamed, in the nearest folder above it that exists. Without it, as when that
    /// folder cannot be watched, only the files are followed.
    /// </summary>
    private void WatchParent(WatchedFolder watched, Log log)
    {
        // Each time anew: the folder that was watched may have been replaced itself. Again when the nearest one is another one afterwards.
        const int maximumAttempts = 3;
        for (var attempt = 0; attempt < maximumAttempts; attempt++)
        {
            log.Retire(watched.ParentWatcher);
            watched.ParentWatcher = null;
            var (parent, name) = FindExistingParent(watched.Folder.Path);
            if (parent is null || watched.ParentFailures > MaximumRetries)
            {
                return;
            }

            try
            {
                watched.ParentWatcher = Start(watched, log, () => this.environment.WatchSubfolder(parent, name, () => this.OnFolderReplaced(watched, true), () => this.OnFolderReplaced(watched, false)));
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                return;
            }

            if (string.Equals(FindExistingParent(watched.Folder.Path).Parent, parent, StringComparison.Ordinal))
            {
                return;
            }
        }
    }

    /// <summary>
    /// Starts a watcher.
    /// </summary>
    /// <returns>The watcher, or <see langword="null"/> when it reported a failure while it started, as for a folder of the Windows Subsystem for Linux.</returns>
    private static IDisposable? Start(WatchedFolder watched, Log log, Func<IDisposable> start)
    {
        watched.HasFailedToStart = false;
        watched.IsStarting = true;
        try
        {
            var watcher = start();
            if (!watched.HasFailedToStart)
            {
                return watcher;
            }

            log.Retire(watcher);
            return null;
        }
        finally
        {
            watched.IsStarting = false;
        }
    }

    private static (string? Parent, string Name) FindExistingParent(string path)
    {
        while (true)
        {
            var parent = Path.GetDirectoryName(path);
            if (string.IsNullOrEmpty(parent))
            {
                return (null, string.Empty);
            }

            if (Directory.Exists(parent))
            {
                return (parent, Path.GetFileName(path));
            }

            path = parent;
        }
    }

    /// <summary>
    /// Finds the resource names of the embedded catalogs and of the .po files that are on this machine now, with the full paths of the latter.
    /// </summary>
    private Dictionary<string, string?> FindNames(Log log, out bool areAllFound)
    {
        areAllFound = true;
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var folder in this.folders)
            {
                folder.AddFiles(files, this.domain);
            }

            foreach (var file in this.locations.Files)
            {
                if (File.Exists(file.Value))
                {
                    files[CatalogResources.Prefix + file.Key] = file.Value;
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A folder that is being replaced; the change that follows reads it again.
            areAllFound = false;
            log.Warnings.Add($"Sundew.GetText: finding the .po files of the domain '{this.domain}' failed: {exception.Message}");
        }

        var names = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in this.source.GetResourceNames())
        {
            names[name] = null;
        }

        foreach (var file in files)
        {
            names[file.Key] = file.Value;
        }

        return names;
    }

    private ReadResult Read(CultureCatalog culture, Dictionary<string, string?> names, Log log, bool isLastTry)
    {
        var name = CatalogResources.Find(names.Keys, this.domain, culture.Name, culture.IsRead ? new List<string>() : log.Warnings);
        var path = name is null ? null : names[name];
        if (path is null)
        {
            // No file: the embedded catalog, if there is one.
            if (culture.IsRead && culture.Path is null && string.Equals(culture.ResourceName, name, StringComparison.Ordinal))
            {
                return ReadResult.Unchanged;
            }

            culture.Set(name, null, null);
            culture.Catalog = this.LoadEmbedded(culture.Name, name, log);
            return ReadResult.Changed;
        }

        byte[] content;
        try
        {
            content = this.environment.ReadFile(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            if (isLastTry)
            {
                this.Fail(culture, exception, log);
                return ReadResult.Unchanged;
            }

            this.UseEmbeddedUntilRead(culture, name, log);
            return ReadResult.Busy;
        }

        if (culture.IsRead && string.Equals(culture.Path, path, StringComparison.Ordinal) && culture.Content != null && content.AsSpan().SequenceEqual(culture.Content))
        {
            return ReadResult.Unchanged;
        }

        if (content.Length == 0 && !isLastTry)
        {
            // Emptied before it is written.
            this.UseEmbeddedUntilRead(culture, name, log);
            return ReadResult.Busy;
        }

        var catalogCulture = CatalogCulture.Get(culture.Name);
        try
        {
            var catalog = new Catalog(new PoLoader(content, path), catalogCulture);
            culture.Set(name, path, content);
            culture.Catalog = catalog;
            return ReadResult.Changed;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            this.UseEmbeddedUntilRead(culture, name, log);
            culture.Set(name, path, content);
            this.Fail(culture, exception, log);
            return ReadResult.Unchanged;
        }
    }

    private void UseEmbeddedUntilRead(CultureCatalog culture, string? name, Log log)
    {
        if (!culture.IsRead)
        {
            culture.Catalog = this.LoadEmbedded(culture.Name, name, log);
        }
    }

    private Catalog? LoadEmbedded(string cultureName, string? resourceName, Log log)
    {
        if (resourceName is null)
        {
            return null;
        }

        try
        {
            return this.source.LoadResource(resourceName, cultureName);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            log.Failures.Add(new CatalogLoadFailed(this.domain, cultureName, this.source, exception));
            return null;
        }
    }

    private void Fail(CultureCatalog culture, Exception exception, Log log)
    {
        log.Failures.Add(new CatalogLoadFailed(this.domain, culture.Name, this.source, exception));
    }

    /// <summary>
    /// The catalog of a culture and what it was read from.
    /// </summary>
    private sealed class CultureCatalog
    {
        public CultureCatalog(string name)
        {
            this.Name = name;
        }

        public string Name { get; }

        /// <summary>
        /// Gets or sets the catalog read last without an error.
        /// </summary>
        public Catalog? Catalog { get; set; }

        /// <summary>
        /// Gets a value indicating whether the file, or the fact that there is none, was read.
        /// </summary>
        public bool IsRead { get; private set; }

        public string? ResourceName { get; private set; }

        public string? Path { get; private set; }

        public byte[]? Content { get; private set; }

        public void Set(string? resourceName, string? path, byte[]? content)
        {
            this.IsRead = true;
            this.ResourceName = resourceName;
            this.Path = path;
            this.Content = content;
        }
    }

    /// <summary>
    /// A folder and its watchers.
    /// </summary>
    private sealed class WatchedFolder
    {
        public WatchedFolder(CatalogFolder folder)
        {
            this.Folder = folder;
        }

        public CatalogFolder Folder { get; }

        /// <summary>
        /// Gets or sets the watcher of the folder, or <see langword="null"/> while it is to be started.
        /// </summary>
        public IDisposable? Watcher { get; set; }

        /// <summary>
        /// Gets or sets the watcher that tells when the folder is replaced by another one.
        /// </summary>
        public IDisposable? ParentWatcher { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the folder exists and cannot be watched, so that its files are read once.
        /// </summary>
        public bool IsUnwatchable { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a watcher is being started; it may call back on the same thread, inside the lock.
        /// </summary>
        public bool IsStarting { get; set; }

        public bool HasFailedToStart { get; set; }

        /// <summary>
        /// Gets or sets how many times the watcher of the folder failed since the last change that was reported.
        /// </summary>
        public int Failures { get; set; }

        /// <summary>
        /// Gets or sets how many times the watcher of the parent folder failed since the last change it reported.
        /// </summary>
        public int ParentFailures { get; set; }
    }

    /// <summary>
    /// What to report and to dispose once the lock is released.
    /// </summary>
    private sealed class Log
    {
        private readonly List<IDisposable> retired = new List<IDisposable>();

        public List<string> Warnings { get; } = new List<string>();

        public List<CatalogLoadFailed> Failures { get; } = new List<CatalogLoadFailed>();

        public void Retire(IDisposable? watcher)
        {
            if (watcher != null)
            {
                this.retired.Add(watcher);
            }
        }

        public void Write()
        {
            foreach (var watcher in this.retired)
            {
                watcher.Dispose();
            }

            foreach (var warning in this.Warnings)
            {
                Trace.TraceWarning(warning);
            }

            foreach (var failure in this.Failures)
            {
                Trace.TraceError($"Sundew.GetText: loading the '{failure.CultureName}' catalog of the domain '{failure.Domain}' from {failure.Source} failed, so the texts loaded before, if any, are kept: {failure.Exception}");
            }
        }
    }
}
