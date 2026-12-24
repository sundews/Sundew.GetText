// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ArgumentNames.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Markup;
using Sundew.GetText.Internal;

/// <summary>
/// The argument names of each XAML file, registered by the module initializers the Sundew.GetText.WinUI generator emits; not
/// meant to be called by hand.
/// </summary>
/// <remarks>
/// <para>
/// The generator names <c>sgt:Localizations.ArgumentN</c> after the last segment of its binding path and registers the names per XAML
/// file, keyed by (context, text) and, only where one file uses a text with different names, the element's x:Name. At run time the file of
/// a usage is identified from WinUI's service provider, so usages in other files and other assemblies never interfere.
/// </para>
/// <para>
/// The file of a usage is found from WinUI's service provider: <c>IUriContext.BaseUri</c> names it in a page, user control, window or
/// resource dictionary file and its setters; in a template, <c>IRootObjectProvider.RootObject</c> is the root of the file that defines the
/// template (an x:Class is matched in its own assembly); a theme dictionary loaded without Source is recognised by its keys, for usages of
/// its own library's {l:Localize} (or, in the application, {sgt:Localize}). The root of a template in App.xaml cannot be read, and XAML
/// loaded by XamlReader.Load cannot be identified: there the holes show as written unless the element form
/// (<c>sgt:Localizations.Arguments</c>) names the values.
/// </para>
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class ArgumentNames
{
    private const int MaxSamples = 10000;
    private static readonly List<double> IdentifySamples = new List<double>();
    private static readonly Lazy<string> ApplicationAssemblyName = new Lazy<string>(() => Assembly.GetEntryAssembly()?.GetName().Name ?? string.Empty);
    private static bool isMeasuring;

    /// <summary>
    /// Gets or sets a value indicating whether ProvideValue calls are counted and identifications timed, for the development tester.
    /// </summary>
    internal static bool IsMeasuring
    {
        get => Volatile.Read(ref isMeasuring);
        set => Volatile.Write(ref isMeasuring, value);
    }

    /// <summary>
    /// Gets the number of registered entries.
    /// </summary>
    internal static int Count => Table.Count;

    /// <summary>
    /// Gets the table.
    /// </summary>
    internal static NameTable Table { get; } = new NameTable();

    /// <summary>
    /// Declares a XAML file and how the run time recognises it.
    /// </summary>
    /// <param name="source">The registering assembly.</param>
    /// <param name="uri">The file's ms-appx URI, or <see langword="null"/>.</param>
    /// <param name="alternateUris">Other URIs WinUI reports for the file, or <see langword="null"/>.</param>
    /// <param name="xClass">The file's x:Class, or <see langword="null"/>.</param>
    /// <param name="isApplication">Whether the file is App.xaml.</param>
    /// <param name="fingerprint">The keys of a theme dictionary loaded without Source (strings and types), or <see langword="null"/>.</param>
    /// <param name="file">The file's path in its project, which tells files apart that have neither a URI nor an x:Class.</param>
    /// <returns>The file's identity, for <see cref="Register"/>.</returns>
    public static string Root(string source, string? uri, string[]? alternateUris, string? xClass, bool isApplication, object[]? fingerprint, string file)
    {
        return Table.Root(source ?? throw new ArgumentNullException(nameof(source)), uri, alternateUris, xClass, isApplication, fingerprint, file ?? throw new ArgumentNullException(nameof(file)));
    }

    /// <summary>
    /// Registers the argument names of a text in a XAML file.
    /// </summary>
    /// <param name="root">The file, from <see cref="Root"/>.</param>
    /// <param name="context">The context (msgctxt), or <see langword="null"/>.</param>
    /// <param name="text">The msgid.</param>
    /// <param name="pluralText">The msgid_plural, or <see langword="null"/>.</param>
    /// <param name="elementName">The x:Name of the elements the entry is for, or <see langword="null"/> for the file's default.</param>
    /// <param name="names">The name of each Localizations.ArgumentN, by N.</param>
    /// <param name="countName">The name derived for Localizations.Count, or <see langword="null"/>.</param>
    public static void Register(string root, string? context, string text, string? pluralText, string? elementName, string?[] names, string? countName)
    {
        Table.Register(
            root ?? throw new ArgumentNullException(nameof(root)),
            context,
            text ?? throw new ArgumentNullException(nameof(text)),
            pluralText,
            elementName,
            new ArgumentNameEntry(names ?? throw new ArgumentNullException(nameof(names)), countName));
    }

    /// <summary>
    /// Gets how long identifying a XAML file took, in microseconds, for the first identifications while <see cref="IsMeasuring"/> was set.
    /// </summary>
    /// <returns>The durations.</returns>
    internal static IReadOnlyList<double> GetIdentifyMicroseconds()
    {
        lock (IdentifySamples)
        {
            return IdentifySamples.ToArray();
        }
    }

    /// <summary>
    /// Identifies the XAML file a ProvideValue call comes from.
    /// </summary>
    /// <param name="serviceProvider">The service provider of the call.</param>
    /// <param name="target">The target object, never a Setter: reading a Setter's dictionary would re-enter the parser.</param>
    /// <param name="xamlAssemblyName">The name of the library whose own extension the usage is, or <see langword="null"/> for {sgt:Localize}.</param>
    /// <returns>The file, or <see langword="null"/> when it is unknown or has no names.</returns>
    internal static string? Identify(IXamlServiceProvider serviceProvider, object target, string? xamlAssemblyName)
    {
        if (!IsMeasuring)
        {
            return IdentifyAndTrace(serviceProvider, target, xamlAssemblyName);
        }

        var start = Stopwatch.GetTimestamp();
        try
        {
            return IdentifyAndTrace(serviceProvider, target, xamlAssemblyName);
        }
        finally
        {
            var microseconds = (Stopwatch.GetTimestamp() - start) * 1_000_000.0 / Stopwatch.Frequency;
            lock (IdentifySamples)
            {
                if (IdentifySamples.Count < MaxSamples)
                {
                    IdentifySamples.Add(microseconds);
                }
            }
        }
    }

    private static string? IdentifyAndTrace(IXamlServiceProvider serviceProvider, object target, string? xamlAssemblyName)
    {
        var file = IdentifyCore(serviceProvider, target, xamlAssemblyName ?? ApplicationAssemblyName.Value, out var how);
        if (file is null)
        {
            Trace.TraceInformation($"Sundew.GetText: no argument names for a usage on {target.GetType().Name}: {how}; named holes without the element form stay raw.");
        }

        return file;
    }

    private static string? IdentifyCore(IXamlServiceProvider serviceProvider, object target, string xamlAssemblyName, out string how)
    {
        Uri? uri = null;
        try
        {
            uri = (serviceProvider.GetService(typeof(IUriContext)) as IUriContext)?.BaseUri;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Trace.TraceInformation($"Sundew.GetText: IUriContext threw {exception.GetType().Name}.");
        }

        if (uri != null)
        {
            how = "the file " + uri + " (IUriContext) has no names for the text";
            return Table.FindByUri(uri.ToString());
        }

        object? root;
        try
        {
            root = (serviceProvider.GetService(typeof(IRootObjectProvider)) as IRootObjectProvider)?.RootObject;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            how = $"RootObject threw 0x{exception.HResult:X8}";
            return Table.FindAfterRootObjectThrew(exception.HResult);
        }

        if (root is null)
        {
            how = "no root object";
            return null;
        }

        Uri? rootUri = null;
        try
        {
            rootUri = root switch
            {
                FrameworkElement frameworkElement => frameworkElement.BaseUri,
                ResourceDictionary resourceDictionary => resourceDictionary.Source,
                _ => null,
            };
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Trace.TraceInformation($"Sundew.GetText: the URI of the root object threw {exception.GetType().Name}.");
        }

        if (rootUri != null)
        {
            how = "the file " + rootUri + " (root object) has no names for the text";
            return Table.FindByUri(rootUri.ToString());
        }

        var byClass = Table.FindByClass(TypeNames(root.GetType()));
        if (byClass != null)
        {
            how = "x:Class";
            return byClass;
        }

        if (root is ResourceDictionary dictionary)
        {
            how = "a resource dictionary without Source that matches no theme dictionary of " + xamlAssemblyName + ", or several";
            return Table.FindByFingerprint(dictionary.Count, dictionary.ContainsKey, xamlAssemblyName);
        }

        how = "the root object " + root.GetType().FullName + " has no URI (XamlReader.Load?)";
        return null;
    }

    private static IEnumerable<(string TypeName, string? AssemblyName)> TypeNames(Type type)
    {
        for (var current = type; current != null && current != typeof(object); current = current.BaseType)
        {
            if (current.FullName is { } name)
            {
                yield return (name, current.Assembly.GetName().Name);
            }
        }
    }
}
