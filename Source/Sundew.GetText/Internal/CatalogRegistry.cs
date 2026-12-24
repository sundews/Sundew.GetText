// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogRegistry.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

/// <summary>
/// The catalog sources registered per domain, shared by every <see cref="LocalizationManager"/>, and the catalogs loaded from them.
/// </summary>
/// <remarks>
/// A separate static class, so that registering catalogs, which generated module initializers do before Main under NativeAOT, never
/// runs the static state of <see cref="LocalizationManager"/> and so never fixes the culture of <see cref="LocalizationManager.Default"/>.
/// Readers never lock: the domains are a copy-on-write dictionary published with <see cref="Volatile"/>.
/// </remarks>
internal static class CatalogRegistry
{
    private const int MinimumManagerCapacity = 16;
    private static readonly object Gate = new object();
    private static readonly ConcurrentDictionary<string, bool> SeenDomains = new ConcurrentDictionary<string, bool>(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, bool> TriedModules = new ConcurrentDictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
    private static readonly List<WeakReference<LocalizationManager>> Managers = new List<WeakReference<LocalizationManager>>();
    private static Dictionary<string, DomainEntry> domains = new Dictionary<string, DomainEntry>(StringComparer.Ordinal);
    private static Dictionary<string, string> assemblyDomains = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private static int version;
    private static int managerCapacity = MinimumManagerCapacity;

    // The live computations and loads running on this thread, and what they postponed (see DeferLoadFailed).
    [ThreadStatic]
    private static int deferDepth;
    [ThreadStatic]
    private static List<CatalogLoadFailed>? deferredFailures;
    [ThreadStatic]
    private static bool isNotifyManagersDeferred;

    /// <summary>
    /// Occurs when a catalog source throws while it loads a catalog, for the shared registrations and for the catalog overrides of every
    /// manager. It is the event behind <see cref="LocalizationManager.CatalogLoadFailed"/>; each subscriber is isolated and its exceptions are traced.
    /// </summary>
    public static event EventHandler<CatalogLoadFailed>? LoadFailed;

    /// <summary>
    /// Gets a number that changes whenever a registration changes, so that live values recompute on their next read.
    /// </summary>
    public static int Version => Volatile.Read(ref version);

    /// <summary>
    /// Registers a catalog source for a domain. Registering a source equal to one already registered for the domain changes nothing.
    /// </summary>
    /// <param name="domain">The domain.</param>
    /// <param name="source">The source.</param>
    /// <returns>A token that removes the source again.</returns>
    public static IDisposable Register(string domain, ICatalogSource source)
    {
        if (string.IsNullOrEmpty(domain))
        {
            throw new ArgumentException("The domain must not be null or empty.", nameof(domain));
        }

        if (source is null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        Registration registration;
        lock (Gate)
        {
            var registrations = domains.TryGetValue(domain, out var entry) ? entry.Registrations : Array.Empty<Registration>();
            foreach (var existing in registrations)
            {
                if (existing.Source.Equals(source))
                {
                    return Registration.None;
                }
            }

            registration = new Registration(domain, source);
            var updated = new List<Registration>(registrations.Length + 1) { registration };
            foreach (var existing in registrations)
            {
                AddIfAlive(updated, existing);
            }

            Publish(domain, updated.ToArray());
        }

        registration.RemoveWhenUnloading();
        RefreshIfSeen(domain);
        NotifyManagers();
        return registration;
    }

    /// <summary>
    /// Removes a registration.
    /// </summary>
    /// <param name="registration">The registration.</param>
    /// <param name="isUnloading">
    /// Whether the assembly of the source is unloading, which a finalizer may have started: the live translations and the managers are then notified
    /// on a thread of the thread pool, so that no code of the application runs on that of the finalizer.
    /// </param>
    public static void Unregister(Registration registration, bool isUnloading)
    {
        lock (Gate)
        {
            if (!domains.TryGetValue(registration.Domain, out var entry) || Array.IndexOf(entry.Registrations, registration) < 0)
            {
                return;
            }

            var updated = new List<Registration>(entry.Registrations.Length);
            foreach (var existing in entry.Registrations)
            {
                if (!ReferenceEquals(existing, registration))
                {
                    AddIfAlive(updated, existing);
                }
            }

            Publish(registration.Domain, updated.ToArray());
        }

        if (isUnloading)
        {
            ThreadPool.UnsafeQueueUserWorkItem(static domain => NotifyUnregistered((string)domain!), registration.Domain);
        }
        else
        {
            NotifyUnregistered(registration.Domain);
        }
    }

    /// <summary>
    /// Drops the loaded catalogs of a registration's domain and refreshes the live translations, because its source has other texts now.
    /// The other sources of the domain are asked again too. Does nothing when the registration was removed.
    /// </summary>
    /// <param name="registration">The registration.</param>
    /// <param name="areTextsChanged">
    /// <see langword="false"/> when only the languages of the source or the <see cref="CatalogMode"/> changed, so that the loaded catalogs are kept.
    /// </param>
    public static void Refresh(Registration registration, bool areTextsChanged)
    {
        lock (Gate)
        {
            if (!domains.TryGetValue(registration.Domain, out var entry) || Array.IndexOf(entry.Registrations, registration) < 0)
            {
                return;
            }

            Publish(registration.Domain, entry.Registrations, areTextsChanged ? null : entry.Catalogs);
        }

        if (areTextsChanged)
        {
            RefreshIfSeen(registration.Domain);
        }

        NotifyManagers();
    }

    /// <summary>
    /// Gets the highest mode of the registered catalogs.
    /// </summary>
    /// <returns>The mode.</returns>
    public static CatalogMode GetMode()
    {
        var mode = CatalogMode.Compiled;
        foreach (var entry in Volatile.Read(ref domains).Values)
        {
            var entryMode = entry.GetMode();
            mode = entryMode > mode ? entryMode : mode;
        }

        return mode;
    }

    /// <summary>
    /// Adds the cultures of the registered catalogs and the languages of their msgids.
    /// </summary>
    /// <param name="cultures">Receives the cultures.</param>
    /// <param name="overrides">The domains whose registered catalogs are not used, or <see langword="null"/>. Their msgids are the same.</param>
    /// <param name="failures">Receives the sources that failed.</param>
    public static void AddCultures(CultureListBuilder cultures, IReadOnlyDictionary<string, ICatalogSource>? overrides, List<CatalogLoadFailed> failures)
    {
        foreach (var entry in Volatile.Read(ref domains).Values)
        {
            entry.AddCultures(cultures, overrides is null || !overrides.ContainsKey(entry.Domain), failures);
        }
    }

    /// <summary>
    /// Adds the cultures of the registered catalogs of one domain and the language of its msgids.
    /// </summary>
    /// <remarks>
    /// As for a lookup, the module initializer of the assembly the domain is named after is run when nothing is registered yet.
    /// </remarks>
    /// <param name="domain">The domain.</param>
    /// <param name="cultures">Receives the cultures.</param>
    /// <param name="includeCatalogs">Whether the registered catalogs are used; the msgids are the same if they are not.</param>
    /// <param name="failures">Receives the sources that failed.</param>
    public static void AddCultures(string domain, CultureListBuilder cultures, bool includeCatalogs, List<CatalogLoadFailed> failures)
    {
        if (!Volatile.Read(ref domains).TryGetValue(domain, out var entry) && RunModuleConstructorsOnce(domain))
        {
            Volatile.Read(ref domains).TryGetValue(domain, out entry);
        }

        entry?.AddCultures(cultures, includeCatalogs, failures);
    }

    /// <summary>
    /// Gets the culture names of a source, treating a source that fails as having no catalogs.
    /// </summary>
    /// <param name="source">The source.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="getCultureNames">Gets the names, on behalf of the source.</param>
    /// <param name="failures">Receives the failure, with an empty culture name, to be raised with <see cref="RaiseLoadFailed"/> once the result is cached.</param>
    /// <returns>The culture names.</returns>
    public static IReadOnlyCollection<string> GetCultureNames(ICatalogSource source, string domain, Func<IReadOnlyCollection<string>?> getCultureNames, List<CatalogLoadFailed> failures)
    {
        try
        {
            // Copied: a source written by an application may return a collection it changes later.
            return getCultureNames() is { } cultureNames ? new List<string>(cultureNames) : Array.Empty<string>();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Trace.TraceError($"Sundew.GetText: finding the cultures of the domain '{domain}' in {source} failed, so they are not available: {exception}");
            failures.Add(new CatalogLoadFailed(domain, string.Empty, source, exception));
            return Array.Empty<string>();
        }
    }

    /// <summary>
    /// Gets the catalogs of a domain for a culture name, loading them on first use.
    /// </summary>
    /// <param name="domain">The domain.</param>
    /// <param name="cultureName">The culture name.</param>
    /// <remarks>
    /// A source that fails is reported through <see cref="LoadFailed"/> after the result is cached and outside any lock (for a live
    /// translation, after its computation), so a subscriber that translates in the same domain and culture gets the cached result instead of
    /// loading again.
    /// </remarks>
    /// <returns>The catalogs, or <see langword="null"/> when nothing is registered for the domain; that answer is not cached.</returns>
    public static CatalogSet? GetCatalogs(string domain, string cultureName)
    {
        var entry = GetEntry(domain);
        if (entry is null)
        {
            return null;
        }

        if (entry.Catalogs.TryGetValue(cultureName, out var catalogs))
        {
            return catalogs;
        }

        // Postponed, because a source may also raise a failure itself while it loads, as an EmbeddedCatalogSource does that another source asks.
        DeferLoadFailed();
        try
        {
            var failures = new List<CatalogLoadFailed>();
            catalogs = entry.Catalogs.GetOrAdd(cultureName, static (name, state) => Load(state.Entry, name, state.Failures), (Entry: entry, Failures: failures));
            RaiseLoadFailed(failures);
        }
        finally
        {
            EndDeferLoadFailed();
        }

        return catalogs;
    }

    /// <summary>
    /// Gets the domain under which the specified assembly registered its embedded catalogs.
    /// </summary>
    /// <param name="assemblyName">The simple name of the assembly.</param>
    /// <param name="domain">The domain.</param>
    /// <returns><see langword="true"/> if the assembly registered embedded catalogs; otherwise, <see langword="false"/>.</returns>
    public static bool TryGetDomain(string assemblyName, out string? domain)
    {
        if (Volatile.Read(ref assemblyDomains).TryGetValue(assemblyName, out domain))
        {
            return true;
        }

        if (RunModuleConstructorsOnce(assemblyName))
        {
            return Volatile.Read(ref assemblyDomains).TryGetValue(assemblyName, out domain);
        }

        return false;
    }

    /// <summary>
    /// Loads a catalog from a source, treating a source that fails as having no catalog for the culture.
    /// </summary>
    /// <remarks>
    /// Any exception but <see cref="OutOfMemoryException"/> counts as a failure: a corrupt MO file or a custom source can fail in ways
    /// no list foresees, and a broken translation must not break the lookups and live translations that use it.
    /// </remarks>
    /// <param name="source">The source.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="cultureName">The culture name.</param>
    /// <param name="failures">Receives the failure, to be raised with <see cref="RaiseLoadFailed"/> once the result is cached.</param>
    /// <returns>The catalog, or <see langword="null"/>.</returns>
    public static Catalog? TryLoad(ICatalogSource source, string domain, string cultureName, List<CatalogLoadFailed> failures)
    {
        try
        {
            return source.TryLoad(domain, cultureName);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Trace.TraceError($"Sundew.GetText: loading the '{cultureName}' catalog of the domain '{domain}' from {source} failed, so its texts are not translated: {exception}");
            failures.Add(new CatalogLoadFailed(domain, cultureName, source, exception));

            return null;
        }
    }

    /// <summary>
    /// Raises <see cref="LoadFailed"/> for each failure, on the calling thread. Call it after the result of the load is cached and outside
    /// any lock. While a live translation computes or a catalog is loaded on this thread (inside <see cref="DeferLoadFailed"/>), the failures
    /// are kept and raised when the outermost computation has released its lock, or the catalog is cached.
    /// </summary>
    /// <param name="failures">The failures, collected on the calling thread.</param>
    public static void RaiseLoadFailed(List<CatalogLoadFailed> failures)
    {
        if (failures.Count == 0)
        {
            return;
        }

        if (deferDepth > 0)
        {
            (deferredFailures ??= new List<CatalogLoadFailed>()).AddRange(failures);
            return;
        }

        Raise(failures);
    }

    /// <summary>
    /// Postpones <see cref="LoadFailed"/>, and the property changes of a registration that the computation causes, on this thread until
    /// <see cref="EndDeferLoadFailed"/>: a live translation computes under its lock, and a subscriber must neither run under it (it may wait for
    /// another thread that reads the same translation) nor change the culture in the middle of the computation. The load of a catalog postpones
    /// them too, until its result is cached: a subscriber that translates would otherwise load the catalog, and be called, again and again.
    /// </summary>
    public static void DeferLoadFailed()
    {
        deferDepth++;
    }

    /// <summary>
    /// Ends <see cref="DeferLoadFailed"/>; the outermost end raises the failures postponed on this thread. Call it outside the lock.
    /// </summary>
    public static void EndDeferLoadFailed()
    {
        if (--deferDepth != 0)
        {
            return;
        }

        if (isNotifyManagersDeferred)
        {
            isNotifyManagersDeferred = false;
            NotifyManagers();
        }

        var failures = deferredFailures;
        if (failures is null || failures.Count == 0)
        {
            return;
        }

        deferredFailures = null;
        Raise(failures);
    }

    private static void Raise(List<CatalogLoadFailed> failures)
    {
        foreach (var failure in failures)
        {
            var handlers = LoadFailed;
            if (handlers is null)
            {
                return;
            }

            // Each handler is called on its own: invoking the event would stop at the first one that throws.
            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((EventHandler<CatalogLoadFailed>)handler).Invoke(null, failure);
                }
                catch (Exception exception)
                {
                    Trace.TraceError($"Sundew.GetText: a CatalogLoadFailed subscriber threw: {exception}");
                }
            }
        }
    }

    /// <summary>
    /// Adds a manager to the managers that are invalidated when a registration changes a domain that has been looked up.
    /// </summary>
    /// <param name="manager">The manager, which is referenced weakly.</param>
    public static void AddManager(LocalizationManager manager)
    {
        lock (Managers)
        {
            if (Managers.Count >= managerCapacity)
            {
                Managers.RemoveAll(x => !x.TryGetTarget(out _));
                managerCapacity = Math.Max(MinimumManagerCapacity, Managers.Count * 2);
            }

            Managers.Add(new WeakReference<LocalizationManager>(manager));
        }
    }

    private static void NotifyUnregistered(string domain)
    {
        RefreshIfSeen(domain);
        NotifyManagers();
    }

    private static DomainEntry? GetEntry(string domain)
    {
        var seen = SeenDomains.ContainsKey(domain);
        Volatile.Read(ref domains).TryGetValue(domain, out var entry);
        if (seen)
        {
            return entry;
        }

        // Under JIT a module initializer runs only once code of its module runs, so a lookup can come before the library registered its
        // catalogs. The default domain is the assembly name, so that assembly's initializer is run once and the lookup retried. The domain
        // is marked as seen afterwards, so that the registration this causes does not refresh live values in the middle of a lookup.
        if (entry is null)
        {
            RunModuleConstructorsOnce(domain);
        }

        SeenDomains.TryAdd(domain, true);

        // Pairs with the barrier in RefreshIfSeen: either this read sees a registration made concurrently, or that registration sees the domain as seen.
        Interlocked.MemoryBarrier();
        Volatile.Read(ref domains).TryGetValue(domain, out entry);
        return entry;
    }

    private static CatalogSet Load(DomainEntry entry, string cultureName, List<CatalogLoadFailed> failures)
    {
        List<Catalog>? catalogs = null;
        foreach (var registration in entry.Registrations)
        {
            var catalog = registration.TryLoad(cultureName, failures);
            if (catalog != null)
            {
                catalogs ??= new List<Catalog>(entry.Registrations.Length);
                catalogs.Add(catalog);
            }
        }

        return catalogs is null ? CatalogSet.Empty : new CatalogSet(catalogs.ToArray());
    }

    private static void AddIfAlive(List<Registration> registrations, Registration registration)
    {
        if (registration.IsAlive)
        {
            registrations.Add(registration);
        }
        else
        {
            registration.StopWatching();
        }
    }

    private static void Publish(string domain, Registration[] registrations, ConcurrentDictionary<string, CatalogSet>? catalogs = null)
    {
        var updated = new Dictionary<string, DomainEntry>(domains, StringComparer.Ordinal);
        if (registrations.Length == 0)
        {
            updated.Remove(domain);
        }
        else
        {
            updated[domain] = new DomainEntry(domain, registrations, catalogs);
        }

        var updatedAssemblyDomains = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in updated.Values)
        {
            foreach (var registration in entry.Registrations)
            {
                if (registration.Source is EmbeddedCatalogSource embedded && !updatedAssemblyDomains.ContainsKey(embedded.AssemblyName))
                {
                    updatedAssemblyDomains.Add(embedded.AssemblyName, entry.Domain);
                }
            }
        }

        Volatile.Write(ref domains, updated);
        Volatile.Write(ref assemblyDomains, updatedAssemblyDomains);
        Interlocked.Increment(ref version);
    }

    private static void RefreshIfSeen(string domain)
    {
        Interlocked.MemoryBarrier();
        if (!SeenDomains.ContainsKey(domain))
        {
            return;
        }

        foreach (var manager in GetManagers())
        {
            manager.InvalidateCatalogs(domain);
        }
    }

    /// <summary>
    /// Lets the managers announce the properties that depend on the registrations, after the live translations were refreshed.
    /// </summary>
    private static void NotifyManagers()
    {
        if (deferDepth > 0)
        {
            isNotifyManagersDeferred = true;
            return;
        }

        // Pairs with the barrier in CatalogProperty.Get.
        Interlocked.MemoryBarrier();
        foreach (var manager in GetManagers())
        {
            manager.NotifyCatalogProperties();
        }
    }

    private static List<LocalizationManager> GetManagers()
    {
        lock (Managers)
        {
            var managers = new List<LocalizationManager>(Managers.Count);
            foreach (var reference in Managers)
            {
                if (reference.TryGetTarget(out var manager))
                {
                    managers.Add(manager);
                }
            }

            return managers;
        }
    }

    /// <summary>
    /// Runs the module initializers of the loaded assemblies with the specified simple name, once per name and only under JIT:
    /// under NativeAOT every module initializer has run at startup, so both give the same answer.
    /// </summary>
    private static bool RunModuleConstructorsOnce(string assemblyName)
    {
        if (!RuntimeFeature.IsDynamicCodeSupported || !TriedModules.TryAdd(assemblyName, true))
        {
            return false;
        }

        var ran = false;
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (string.Equals(assembly.GetName().Name, assemblyName, StringComparison.OrdinalIgnoreCase))
            {
                ran |= RunModuleConstructor(assembly.ManifestModule);
            }
        }

        return ran;
    }

    private static bool RunModuleConstructor(Module module)
    {
        try
        {
            RuntimeHelpers.RunModuleConstructor(module.ModuleHandle);
            return true;
        }
        catch (TypeInitializationException exception)
        {
            Trace.TraceError($"Sundew.GetText: the module initializer of {module.Assembly.GetName().Name} failed: {exception}");
            return false;
        }
    }

    private sealed class DomainEntry
    {
        private const int UnknownMode = -1;
        private int mode = UnknownMode;
        private List<string>? cultureNames;

        public DomainEntry(string domain, Registration[] registrations, ConcurrentDictionary<string, CatalogSet>? catalogs)
        {
            this.Domain = domain;
            this.Registrations = registrations;
            this.Catalogs = catalogs ?? new ConcurrentDictionary<string, CatalogSet>(StringComparer.OrdinalIgnoreCase);
        }

        public string Domain { get; }

        public Registration[] Registrations { get; }

        public ConcurrentDictionary<string, CatalogSet> Catalogs { get; }

        /// <summary>
        /// Gets the highest mode of the sources. It is kept, because a source whose mode changes gives the domain a new entry.
        /// </summary>
        /// <returns>The mode.</returns>
        public CatalogMode GetMode()
        {
            var known = Volatile.Read(ref this.mode);
            if (known != UnknownMode)
            {
                return (CatalogMode)known;
            }

            var highest = CatalogMode.Compiled;
            foreach (var registration in this.Registrations)
            {
                var registrationMode = registration.IsAlive ? registration.GetMode() : CatalogMode.Compiled;
                highest = registrationMode > highest ? registrationMode : highest;
            }

            Volatile.Write(ref this.mode, (int)highest);
            return highest;
        }

        /// <summary>
        /// Adds the cultures of the sources and the languages of the msgids. They are kept, because a source whose languages change gives the domain a
        /// new entry.
        /// </summary>
        /// <param name="cultures">Receives the cultures.</param>
        /// <param name="includeCatalogs">Whether to add the cultures of the catalogs and not only the languages of the msgids.</param>
        /// <param name="failures">Receives the sources that failed.</param>
        public void AddCultures(CultureListBuilder cultures, bool includeCatalogs, List<CatalogLoadFailed> failures)
        {
            foreach (var registration in this.Registrations)
            {
                cultures.AddSourceLanguage(registration.IsAlive ? registration.SourceLanguage : null);
            }

            if (!includeCatalogs)
            {
                return;
            }

            var names = Volatile.Read(ref this.cultureNames);
            if (names is null)
            {
                var found = new List<string>();
                foreach (var registration in this.Registrations)
                {
                    if (registration.IsAlive)
                    {
                        found.AddRange(CatalogRegistry.GetCultureNames(registration.Source, this.Domain, registration.GetCultureNames, failures));
                    }
                }

                names = found;
                Volatile.Write(ref this.cultureNames, names);
            }

            cultures.AddCatalogs(names);
        }
    }
}
