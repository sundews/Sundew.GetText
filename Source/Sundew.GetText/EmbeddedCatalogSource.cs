// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EmbeddedCatalogSource.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Resources;
#if NET8_0_OR_GREATER
using System.Runtime.Loader;
#endif
using Sundew.GetText.Internal;
using Sundew.GetText.Loaders;

/// <summary>
/// Loads the catalogs embedded in an assembly: the .po files of the project, as they are or compiled to MO files, and the MO files of the
/// <c>SundewGetTextCatalog</c> item. Their resource names are <c>Sundew.GetText.Catalogs/</c> followed by the file's path in the project.
/// </summary>
/// <remarks>
/// <para>
/// For a culture name c (spelled fr-CA or fr_CA, in any case) the resources are matched by path suffix, in this order:
/// <c>.../c/&lt;domain&gt;</c>, <c>.../c/LC_MESSAGES/&lt;domain&gt;</c>, then <c>.../c</c>, each with <c>.po</c> and then <c>.mo</c>, because the .po
/// is the source of the .mo; the folders in front do not matter.
/// </para>
/// <para>
/// A build that embeds the .po files can also embed where they lie. While they are there, on the machine that built the assembly, the catalogs
/// are read from them instead, new languages included, and a source registered with
/// <see cref="LocalizationManager.RegisterCatalogs(string, ICatalogSource)"/> follows them: saving a .po refreshes the texts of the domain. A .po
/// that is broken keeps the texts it had and raises <see cref="LocalizationManager.CatalogLoadFailed"/>. The files are watched from the first
/// lookup of the domain or the first read of <see cref="LocalizationManager.AvailableCultures"/>. The AppContext switch
/// <c>Sundew.GetText.LiveCatalogs</c> set to false turns this off.
/// </para>
/// <para>The source holds its assembly weakly, so a collectible plugin can unload.</para>
/// </remarks>
public sealed class EmbeddedCatalogSource : ICatalogSource
{
    private readonly WeakReference<Assembly> assembly;
    private readonly int hashCode;
    private readonly Func<Stream?>? openLocations;
    private string[]? resourceNames;
    private string? sourceLanguage;

    /// <summary>
    /// Initializes a new instance of the <see cref="EmbeddedCatalogSource"/> class.
    /// </summary>
    /// <param name="assembly">The assembly with the embedded catalogs.</param>
    public EmbeddedCatalogSource(Assembly assembly)
    {
        if (assembly is null)
        {
            throw new ArgumentNullException(nameof(assembly));
        }

        this.assembly = new WeakReference<Assembly>(assembly);
        this.hashCode = assembly.GetHashCode();
        this.AssemblyName = assembly.GetName().Name ?? string.Empty;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="EmbeddedCatalogSource"/> class with other locations of the .po files than those embedded in the
    /// assembly, for tests.
    /// </summary>
    /// <param name="assembly">The assembly with the embedded catalogs.</param>
    /// <param name="openLocations">Opens the locations.</param>
    /// <param name="environment">The environment the .po files are read and watched in.</param>
    internal EmbeddedCatalogSource(Assembly assembly, Func<Stream?> openLocations, LiveCatalogEnvironment environment)
        : this(assembly)
    {
        this.openLocations = openLocations;
        this.Environment = environment;
    }

    /// <summary>
    /// Gets the environment the .po files are read and watched in.
    /// </summary>
    internal LiveCatalogEnvironment Environment { get; } = LiveCatalogEnvironment.Default;

    /// <summary>
    /// Gets the simple name of the assembly.
    /// </summary>
    internal string AssemblyName { get; }

    /// <summary>
    /// Gets a value indicating whether the assembly is still loaded.
    /// </summary>
    internal bool IsAlive => this.assembly.TryGetTarget(out _);

    /// <inheritdoc/>
    public Catalog? TryLoad(string domain, string cultureName)
    {
        if (domain is null)
        {
            throw new ArgumentNullException(nameof(domain));
        }

        if (cultureName is null)
        {
            throw new ArgumentNullException(nameof(cultureName));
        }

        // Asked directly, or as an override of a manager: the .po files are read as they are now and not watched.
        var live = LiveCatalogs.IsSupported ? LiveCatalogs.TryCreate(domain, this, null) : null;
        if (live != null)
        {
            var failures = new List<CatalogLoadFailed>();
            var catalog = live.TryLoad(cultureName, failures);
            CatalogRegistry.RaiseLoadFailed(failures);
            return catalog;
        }

        var warnings = new List<string>();
        var resourceName = CatalogResources.Find(this.GetResourceNames(), domain, cultureName, warnings);
        foreach (var warning in warnings)
        {
            Trace.TraceWarning(warning);
        }

        return resourceName is null ? null : this.LoadResource(resourceName, cultureName);
    }

    /// <inheritdoc/>
    public IReadOnlyCollection<string> GetCultureNames(string domain)
    {
        if (domain is null)
        {
            throw new ArgumentNullException(nameof(domain));
        }

        var live = LiveCatalogs.IsSupported ? LiveCatalogs.TryCreate(domain, this, null) : null;
        return live is null ? CatalogResources.GetCultureNames(this.GetResourceNames(), domain, out _) : live.GetCultureNames();
    }

    /// <summary>
    /// Determines whether the specified object is an <see cref="EmbeddedCatalogSource"/> for the same assembly.
    /// </summary>
    /// <param name="obj">The object.</param>
    /// <returns><see langword="true"/> if both read the same assembly; otherwise, <see langword="false"/>.</returns>
    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj))
        {
            return true;
        }

        return obj is EmbeddedCatalogSource other
            && this.assembly.TryGetTarget(out var target)
            && other.assembly.TryGetTarget(out var otherTarget)
            && ReferenceEquals(target, otherTarget);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return this.hashCode;
    }

    /// <summary>
    /// Returns a description for diagnostics.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"EmbeddedCatalogSource({this.AssemblyName})";
    }

    /// <summary>
    /// Gets how the catalogs of a domain are used when the source is asked directly or as an override of a manager, so that no file is followed.
    /// </summary>
    /// <param name="domain">The domain.</param>
    /// <returns>The mode.</returns>
    internal CatalogMode GetMode(string domain)
    {
        if (LiveCatalogs.IsSupported && LiveCatalogs.TryCreate(domain, this, null) != null)
        {
            return CatalogMode.Po;
        }

        CatalogResources.GetCultureNames(this.GetResourceNames(), domain, out var hasPo);
        return hasPo ? CatalogMode.Po : CatalogMode.Compiled;
    }

    /// <summary>
    /// Gets the language the msgids of the assembly are written in, its <see cref="NeutralResourcesLanguageAttribute"/>.
    /// </summary>
    /// <returns>The culture name, or <see langword="null"/> when the assembly does not say or is no longer loaded.</returns>
    internal string? GetSourceLanguage()
    {
        if (this.sourceLanguage is null && this.assembly.TryGetTarget(out var target))
        {
            try
            {
                this.sourceLanguage = target.GetCustomAttribute<NeutralResourcesLanguageAttribute>()?.CultureName ?? string.Empty;
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                Trace.TraceWarning($"Sundew.GetText: the neutral language of {this.AssemblyName} could not be read: {exception}");
                this.sourceLanguage = string.Empty;
            }
        }

        return string.IsNullOrEmpty(this.sourceLanguage) ? null : this.sourceLanguage;
    }

    /// <summary>
    /// Gets the resource names of the embedded catalogs.
    /// </summary>
    /// <returns>The names.</returns>
    internal string[] GetResourceNames()
    {
        var names = this.resourceNames;
        if (names != null)
        {
            return names;
        }

        if (!this.assembly.TryGetTarget(out var target))
        {
            return Array.Empty<string>();
        }

        var matching = new List<string>();
        foreach (var name in target.GetManifestResourceNames())
        {
            if (name.StartsWith(CatalogResources.Prefix, StringComparison.Ordinal))
            {
                matching.Add(name);
            }
        }

        names = matching.ToArray();
        this.resourceNames = names;
        return names;
    }

    /// <summary>
    /// Loads an embedded catalog.
    /// </summary>
    /// <param name="resourceName">The resource name.</param>
    /// <param name="cultureName">The culture name.</param>
    /// <returns>The catalog, or <see langword="null"/> when the assembly does not have it or is no longer loaded.</returns>
    internal Catalog? LoadResource(string resourceName, string cultureName)
    {
        using var stream = this.assembly.TryGetTarget(out var target) ? target.GetManifestResourceStream(resourceName) : null;
        if (stream is null)
        {
            return null;
        }

        ILoader loader = CatalogResources.IsPo(resourceName) ? new PoLoader(PoLoader.ReadStream(stream), resourceName) : new MoLoader(stream);
        return new Catalog(loader, CatalogCulture.Get(cultureName));
    }

    /// <summary>
    /// Reads where the .po files of the embedded catalogs lie.
    /// </summary>
    /// <returns>The locations, or <see langword="null"/> when the assembly does not say.</returns>
    internal CatalogLocations? ReadLocations()
    {
        using var stream = this.openLocations is null
            ? this.assembly.TryGetTarget(out var target) ? target.GetManifestResourceStream(CatalogResources.LocationsName) : null
            : this.openLocations();
        return stream is null ? null : CatalogLocations.Read(stream);
    }

    /// <summary>
    /// Calls an action when the assembly starts to unload, which only a collectible one does.
    /// </summary>
    /// <param name="action">The action; it is kept by the assembly's load context.</param>
    internal void OnUnloading(Action action)
    {
#if NET8_0_OR_GREATER
        if (this.assembly.TryGetTarget(out var target) && target.IsCollectible && AssemblyLoadContext.GetLoadContext(target) is { } context)
        {
            context.Unloading += _ => action();
        }
#endif
    }
}
