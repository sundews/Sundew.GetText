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
using Sundew.Base.Notifications;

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
    private static readonly DelegateEvent<CatalogLoadFailed> LoadFailedEvent = new DelegateEvent<CatalogLoadFailed>();
    private static Dictionary<string, DomainEntry> domains = new Dictionary<string, DomainEntry>(StringComparer.Ordinal);
    private static Dictionary<string, string> assemblyDomains = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private static int version;
    private static int managerCapacity = MinimumManagerCapacity;

    // The live computations running on this thread, and the failures they postponed (see DeferLoadFailed).
    [ThreadStatic]
    private static int deferDepth;
    [ThreadStatic]
    private static List<CatalogLoadFailed>? deferredFailures;

    /// <summary>
    /// Gets a number that changes whenever a registration changes, so that live values recompute on their next read.
    /// </summary>
    public static int Version => Volatile.Read(ref version);

    /// <summary>
    /// Gets the event raised when a catalog source throws while it loads a catalog, for the shared registrations and for the catalog
    /// overrides of every manager; each subscriber is isolated and its exceptions are traced.
    /// </summary>
    public static INotify<CatalogLoadFailed> LoadFailed { get; } = new IsolatedNotify<CatalogLoadFailed>(LoadFailedEvent, static _ => null, nameof(LocalizationManager.CatalogLoadFailed));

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
                if (existing.IsAlive)
                {
                    updated.Add(existing);
                }
            }

            Publish(domain, updated.ToArray());
        }

        RefreshIfSeen(domain);
        return registration;
    }

    /// <summary>
    /// Removes a registration.
    /// </summary>
    /// <param name="registration">The registration.</param>
    public static void Unregister(Registration registration)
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
                if (!ReferenceEquals(existing, registration) && existing.IsAlive)
                {
                    updated.Add(existing);
                }
            }

            Publish(registration.Domain, updated.ToArray());
        }

        RefreshIfSeen(registration.Domain);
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

        var failures = new List<CatalogLoadFailed>();
        catalogs = entry.Catalogs.GetOrAdd(cultureName, static (name, state) => Load(state.Entry, name, state.Failures), (Entry: entry, Failures: failures));
        RaiseLoadFailed(failures);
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
    /// any lock. While a live translation computes on this thread (inside <see cref="DeferLoadFailed"/>), the failures are kept and raised
    /// when the outermost computation has released its lock.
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
    /// Postpones <see cref="LoadFailed"/> on this thread until <see cref="EndDeferLoadFailed"/>: a live translation computes under its lock,
    /// and a subscriber must neither run under it (it may wait for another thread that reads the same translation) nor change the culture
    /// in the middle of the computation.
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
            try
            {
                LoadFailedEvent.Raise(failure);
            }
            catch (Exception exception)
            {
                Trace.TraceError($"Sundew.GetText: a CatalogLoadFailed subscriber threw: {exception}");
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
            var catalog = TryLoad(registration.Source, entry.Domain, cultureName, failures);
            if (catalog != null)
            {
                catalogs ??= new List<Catalog>(entry.Registrations.Length);
                catalogs.Add(catalog);
            }
        }

        return catalogs is null ? CatalogSet.Empty : new CatalogSet(catalogs.ToArray());
    }

    private static void Publish(string domain, Registration[] registrations)
    {
        var updated = new Dictionary<string, DomainEntry>(domains, StringComparer.Ordinal);
        if (registrations.Length == 0)
        {
            updated.Remove(domain);
        }
        else
        {
            updated[domain] = new DomainEntry(domain, registrations);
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

        List<LocalizationManager> managers;
        lock (Managers)
        {
            managers = new List<LocalizationManager>(Managers.Count);
            foreach (var reference in Managers)
            {
                if (reference.TryGetTarget(out var manager))
                {
                    managers.Add(manager);
                }
            }
        }

        foreach (var manager in managers)
        {
            manager.InvalidateCatalogs(domain);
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
        public DomainEntry(string domain, Registration[] registrations)
        {
            this.Domain = domain;
            this.Registrations = registrations;
        }

        public string Domain { get; }

        public Registration[] Registrations { get; }

        public ConcurrentDictionary<string, CatalogSet> Catalogs { get; } = new ConcurrentDictionary<string, CatalogSet>(StringComparer.OrdinalIgnoreCase);
    }
}
