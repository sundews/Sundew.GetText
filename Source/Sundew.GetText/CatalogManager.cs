// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogManager.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using System.Collections.Concurrent;
#if NET8_0_OR_GREATER
using System.Diagnostics.CodeAnalysis;
#endif
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;

/// <summary>
/// CatalogManager is a static holder type to cache access to catalog.
/// While it can work for a single catalog as well, a typical scenario would be when each assembly has it's own catalog,
/// such as multiple libraries and executables in larger solutions.
/// Catalog name will be derived from assembly name, or some pattern (as defined by format string).
/// </summary>
/// <remarks>
/// Catalogs are cached per <see cref="CultureInfo.CurrentUICulture"/> and domain, and each is loaded for that culture. New code should use
/// <see cref="LocalizationManager"/>, which follows language changes and falls back from fr-CA to fr.
/// </remarks>
public class CatalogManager
{
    /// <summary>
    /// Gets the catalog for the calling assembly and the current UI culture.
    /// The catalog is loaded on first access and cached per culture and domain.
    /// An empty catalog is returned when no domain can be determined.
    /// </summary>
    /// <remarks>
    /// The calling assembly cannot be determined under NativeAOT; use <see cref="CatalogManager{T}.Catalog"/> or <see cref="GetCatalog(Assembly)"/> there.
    /// </remarks>
    public static Catalog Catalog
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
#if NET8_0_OR_GREATER
        [RequiresDynamicCode("Assembly.GetCallingAssembly fails under NativeAOT; use CatalogManager<T>.Catalog or CatalogManager.GetCatalog(assembly).")]
#endif
        get
        {
            return GetCatalogForDomain(ResolveDomain(Assembly.GetCallingAssembly()));
        }
    }

    /// <summary>
    /// Gets the catalog that is returned when no domain can be determined.
    /// </summary>
    private protected static Catalog EmptyCatalog { get; } = new Catalog(CultureInfo.InvariantCulture);

    /// <summary>
    /// Gets the loaded catalogs per culture and domain.
    /// </summary>
    private protected static ConcurrentDictionary<CultureInfo, ConcurrentDictionary<string, Catalog>> Catalogs { get; } = new ConcurrentDictionary<CultureInfo, ConcurrentDictionary<string, Catalog>>();

    /// <summary>
    /// Gets the pattern type that determines the catalog domain.
    /// </summary>
    private protected static CatalogDomainPattern DomainPattern { get; private set; }

    /// <summary>
    /// Gets the domain name or the domain format pattern.
    /// </summary>
    private protected static string? Pattern { get; private set; }

    /// <summary>
    /// Gets the locale directory, or <see langword="null"/> to use the application folder, <see cref="AppContext.BaseDirectory"/>.
    /// </summary>
    private protected static string? Folder { get; private set; }

    /// <summary>
    /// Gets the catalog for the specified assembly and the current UI culture; the domain follows the pattern set with
    /// <see cref="SetCatalogDomainPattern"/>. Works under NativeAOT.
    /// </summary>
    /// <param name="assembly">The assembly whose catalog is used.</param>
    /// <returns>The catalog, or an empty catalog when no domain can be determined.</returns>
    public static Catalog GetCatalog(Assembly assembly)
    {
        if (assembly is null)
        {
            throw new ArgumentNullException(nameof(assembly));
        }

        return GetCatalogForDomain(ResolveDomain(assembly));
    }

    /// <summary>
    /// Gets the catalog of the specified domain for the current UI culture. Works under NativeAOT.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <returns>The catalog, or an empty catalog when the domain is empty.</returns>
    public static Catalog GetCatalog(string domain)
    {
        if (domain is null)
        {
            throw new ArgumentNullException(nameof(domain));
        }

        return GetCatalogForDomain(domain);
    }

    /// <summary>
    /// Remove all existing catalogs.
    /// </summary>
    public static void Reset()
    {
        Catalogs.Clear();
    }

    /// <summary>
    /// Initialization - set the pattern type, the name/pattern, and optionally a folder path.
    /// </summary>
    /// <param name="patternType">The pattern type that determines how the catalog domain is found.</param>
    /// <param name="pattern">The domain name for <see cref="CatalogDomainPattern.Static"/> or the format pattern for <see cref="CatalogDomainPattern.FormatPattern"/>; not used for <see cref="CatalogDomainPattern.AssemblyName"/>.</param>
    /// <param name="folder">The locale directory, or <see langword="null"/> to use the application folder, <see cref="AppContext.BaseDirectory"/>.</param>
    public static void SetCatalogDomainPattern(CatalogDomainPattern patternType, string? pattern, string? folder = null)
    {
        DomainPattern = patternType;
        Pattern = pattern;
        Folder = folder;
        Reset();
    }

    /// <summary>
    /// Gets the domain of the specified assembly according to the pattern set with <see cref="SetCatalogDomainPattern"/>.
    /// </summary>
    /// <param name="assembly">The assembly.</param>
    /// <param name="replaceUICultureName">A value indicating whether {UICultureName} is replaced in a format pattern; <see cref="CatalogManager{T}"/> never replaced it.</param>
    /// <returns>The domain, or <see langword="null"/>.</returns>
    private protected static string? ResolveDomain(Assembly assembly, bool replaceUICultureName = true)
    {
        switch (DomainPattern)
        {
            case CatalogDomainPattern.AssemblyName:
                return assembly.GetName().Name;
            case CatalogDomainPattern.Static:
                return Pattern;
            case CatalogDomainPattern.FormatPattern:
                var domain = Pattern?.Replace("{AssemblyName}", assembly.GetName().Name)
                    .Replace("{CultureName}", CultureInfo.CurrentCulture.Name);
                return replaceUICultureName ? domain?.Replace("{UICultureName}", CultureInfo.CurrentUICulture.Name) : domain;
            default:
                return null;
        }
    }

    /// <summary>
    /// Gets the catalog of a domain for <see cref="CultureInfo.CurrentUICulture"/>, loading it for that culture on first access.
    /// </summary>
    /// <param name="domain">The domain.</param>
    /// <returns>The catalog, or an empty catalog when the domain is null or white space.</returns>
    private protected static Catalog GetCatalogForDomain(string? domain)
    {
        if (string.IsNullOrWhiteSpace(domain))
        {
            return EmptyCatalog;
        }

        var culture = CultureInfo.CurrentUICulture;
        var cultureCatalogs = Catalogs.GetOrAdd(culture, static _ => new ConcurrentDictionary<string, Catalog>());
        return cultureCatalogs.GetOrAdd(domain!, static (key, state) => new Catalog(key, string.IsNullOrEmpty(Folder) ? AppContext.BaseDirectory : Folder!, state), culture);
    }
}
