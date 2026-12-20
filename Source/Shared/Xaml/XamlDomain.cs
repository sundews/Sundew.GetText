// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlDomain.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Diagnostics;
using System.Reflection;
using System.Threading;

/// <summary>
/// Finds the catalog domain of a XAML usage (decision 25): <c>Domain=</c>, else the library's generated extension, else the assembly of the
/// XAML file (its URI, or on WPF the XAML writer's assembly), else the application's domain, else the entry assembly's name.
/// </summary>
internal static class XamlDomain
{
    private const string PackPrefix = "pack://application:,,,/";
    private const string AvaloniaPrefix = "avares://";
    private const string ComponentSuffix = ";component";

    // The entry assembly does not change, so its name is read once rather than on every usage.
    private static readonly Lazy<string?> EntryAssemblyName = new Lazy<string?>(static () => Assembly.GetEntryAssembly()?.GetName().Name);
    private static string? applicationDomain;
    private static int missingApplicationDomainTraced;

    /// <summary>
    /// Gets the catalog domain of the application, set by the module initializer the generator emits in an app, or <see langword="null"/>.
    /// </summary>
    public static string? ApplicationDomain => Volatile.Read(ref applicationDomain);

    /// <summary>
    /// Sets the catalog domain of the application.
    /// </summary>
    /// <param name="domain">The domain.</param>
    public static void SetApplicationDomain(string domain)
    {
        if (string.IsNullOrWhiteSpace(domain))
        {
            throw new ArgumentException("The domain must not be empty.", nameof(domain));
        }

        Volatile.Write(ref applicationDomain, domain);
    }

    /// <summary>
    /// Gets the name of the assembly a XAML file belongs to from its URI: <c>pack://application:,,,/LibA;component/...</c> (also with a
    /// version or key, <c>/LibA;v2.3.0.0;component/...</c>, cut at the first <c>;</c>) on WPF, <c>avares://LibA/...</c> on Avalonia.
    /// </summary>
    /// <remarks>A WPF URI without an assembly (<c>pack://application:,,,/MainWindow.xaml</c>) is the application's, so it gives none.</remarks>
    /// <param name="uri">The URI, or <see langword="null"/>.</param>
    /// <returns>The assembly name, or <see langword="null"/>.</returns>
    public static string? GetAssemblyName(Uri? uri)
    {
        return uri is null ? null : GetAssemblyName(uri.OriginalString);
    }

    /// <summary>
    /// Gets the name of the assembly a XAML file belongs to from its URI, as <see cref="GetAssemblyName(Uri)"/>.
    /// </summary>
    /// <param name="uri">The URI, or <see langword="null"/>.</param>
    /// <returns>The assembly name, or <see langword="null"/>.</returns>
    public static string? GetAssemblyName(string? uri)
    {
        if (string.IsNullOrEmpty(uri))
        {
            return null;
        }

        string rest;
        if (uri!.StartsWith(PackPrefix, StringComparison.OrdinalIgnoreCase))
        {
            rest = uri.Substring(PackPrefix.Length);
        }
        else if (uri.StartsWith("/", StringComparison.Ordinal))
        {
            rest = uri.Substring(1);
        }
        else if (uri.StartsWith(AvaloniaPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var host = uri.Substring(AvaloniaPrefix.Length);
            var slash = host.IndexOf('/');
            return Unescape(slash < 0 ? host : host.Substring(0, slash));
        }
        else
        {
            return null;
        }

        var end = rest.IndexOf('/');
        var segment = end < 0 ? rest : rest.Substring(0, end);
        var semicolon = segment.IndexOf(';');
        if (semicolon <= 0 || !segment.EndsWith(ComponentSuffix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return Unescape(segment.Substring(0, semicolon));
    }

    /// <summary>
    /// Gets the domain of an assembly: the one it registered its embedded catalogs under, else its name.
    /// </summary>
    /// <param name="assemblyName">The assembly name.</param>
    /// <returns>The domain.</returns>
    public static string FromAssembly(string assemblyName)
    {
        if (LocalizationManager.TryGetDomain(assemblyName, out var domain))
        {
            return domain;
        }

        // The application's own XAML names the application assembly, whose domain the generated initializer set.
        var application = ApplicationDomain;
        if (application != null && string.Equals(assemblyName, EntryAssemblyName.Value, StringComparison.OrdinalIgnoreCase))
        {
            return application;
        }

        return assemblyName;
    }

    /// <summary>
    /// Resolves the domain of a usage in the order of decision 25.
    /// </summary>
    /// <param name="domain">The explicit domain (<c>Domain=</c>), or <see langword="null"/>.</param>
    /// <param name="assemblyDomain">The domain of the library's generated extension, or <see langword="null"/>.</param>
    /// <param name="uriAssembly">The assembly named by the XAML file's URI, or <see langword="null"/>.</param>
    /// <param name="writerAssembly">The assembly of the XAML writer (WPF's Generic.xaml has no URI), or <see langword="null"/>.</param>
    /// <returns>The domain.</returns>
    public static string Resolve(string? domain, string? assemblyDomain, string? uriAssembly, string? writerAssembly)
    {
        if (!string.IsNullOrEmpty(domain))
        {
            return domain!;
        }

        if (!string.IsNullOrEmpty(assemblyDomain))
        {
            return assemblyDomain!;
        }

        if (!string.IsNullOrEmpty(uriAssembly))
        {
            return FromAssembly(uriAssembly!);
        }

        if (!string.IsNullOrEmpty(writerAssembly))
        {
            return FromAssembly(writerAssembly!);
        }

        var application = ApplicationDomain;
        if (application != null)
        {
            return application;
        }

        var entryAssembly = EntryAssemblyName.Value;
        if (Interlocked.Exchange(ref missingApplicationDomainTraced, 1) == 0)
        {
            Trace.TraceInformation($"Sundew.GetText: no application domain is set (the generator sets it in apps), so XAML uses the entry assembly's name '{entryAssembly}'.");
        }

        return entryAssembly ?? "Application";
    }

    private static string Unescape(string name)
    {
        return name.IndexOf('%') < 0 ? name : Uri.UnescapeDataString(name);
    }
}
