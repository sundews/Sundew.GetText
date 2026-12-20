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
using System.Reflection;
using Sundew.GetText.Internal;
using Sundew.GetText.Loaders;

/// <summary>
/// Loads the MO files embedded in an assembly with the <c>SundewGetTextCatalog</c> item, whose resource names are
/// <c>Sundew.GetText.Catalogs/</c> followed by the file's path in the project.
/// </summary>
/// <remarks>
/// For a culture name c (spelled fr-CA or fr_CA, in any case) the resources are matched by path suffix, in this order:
/// <c>.../c/&lt;domain&gt;.mo</c>, <c>.../c/LC_MESSAGES/&lt;domain&gt;.mo</c>, then <c>.../c.mo</c>; the folders in front do not matter.
/// The source holds its assembly weakly, so a collectible plugin can unload.
/// </remarks>
public sealed class EmbeddedCatalogSource : ICatalogSource
{
    /// <summary>
    /// The prefix of the resource names of embedded catalogs.
    /// </summary>
    internal const string ResourcePrefix = "Sundew.GetText.Catalogs/";

    private const string MoFileExtension = ".mo";
    private const string MessagesFolder = "/LC_MESSAGES/";
    private readonly WeakReference<Assembly> assembly;
    private readonly int hashCode;
    private string[]? resourceNames;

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

        if (!this.assembly.TryGetTarget(out var target))
        {
            return null;
        }

        var resourceName = this.FindResource(target, domain, cultureName);
        if (resourceName is null)
        {
            return null;
        }

        using var stream = target.GetManifestResourceStream(resourceName);
        return stream is null ? null : new Catalog(new MoLoader(stream), CatalogCulture.Get(cultureName));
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

    private static IEnumerable<string> GetSpellings(string cultureName)
    {
        yield return cultureName;
        var underscored = cultureName.Replace('-', '_');
        if (!string.Equals(underscored, cultureName, StringComparison.Ordinal))
        {
            yield return underscored;
        }
    }

    private static string? FindShortest(string[] names, string suffix)
    {
        string? found = null;
        foreach (var name in names)
        {
            if (!name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (found is null)
            {
                found = name;
                continue;
            }

            Trace.TraceWarning($"Sundew.GetText: the embedded catalogs '{found}' and '{name}' both match '{suffix}'; the shorter one is used.");
            if (name.Length < found.Length)
            {
                found = name;
            }
        }

        return found;
    }

    private string? FindResource(Assembly target, string domain, string cultureName)
    {
        var names = this.GetResourceNames(target);
        if (names.Length == 0)
        {
            return null;
        }

        var fileName = domain + MoFileExtension;
        foreach (var spelling in GetSpellings(cultureName))
        {
            var found = FindShortest(names, "/" + spelling + "/" + fileName)
                ?? FindShortest(names, "/" + spelling + MessagesFolder + fileName)
                ?? FindShortest(names, "/" + spelling + MoFileExtension);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    private string[] GetResourceNames(Assembly target)
    {
        var names = this.resourceNames;
        if (names != null)
        {
            return names;
        }

        var matching = new List<string>();
        foreach (var name in target.GetManifestResourceNames())
        {
            if (name.StartsWith(ResourcePrefix, StringComparison.Ordinal))
            {
                matching.Add(name);
            }
        }

        names = matching.ToArray();
        this.resourceNames = names;
        return names;
    }
}
