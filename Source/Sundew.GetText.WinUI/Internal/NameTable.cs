// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NameTable.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.Diagnostics;

/// <summary>
/// The argument names of every XAML file that has some (route 1), filled by the generated module initializers, and the rules that find a
/// file from what WinUI's service provider tells: free of WinRT, so they can be tested without a UI thread.
/// </summary>
/// <remarks>
/// A file is known by its ms-appx URI, by its x:Class in its assembly, as App.xaml, or (a theme dictionary loaded without Source) by its
/// keys, only for usages of its own assembly's extension. Lookups never fall back to another file's names: an unknown file gets raw holes.
/// </remarks>
internal sealed class NameTable
{
    /// <summary>The HRESULT of IRootObjectProvider.RootObject in an App.xaml template (E_FAIL: the root, Application, is no DependencyObject).</summary>
    public const int ApplicationRootObjectHResult = unchecked((int)0x80004005);

    private readonly object gate = new object();
    private readonly Dictionary<(string Root, string? Context, string Text, string? PluralText, string? ElementName), ArgumentNameEntry> entries = new Dictionary<(string, string?, string, string?, string?), ArgumentNameEntry>();
    private readonly HashSet<(string Root, string? Context, string Text, string? PluralText, string? ElementName)> conflicts = new HashSet<(string, string?, string, string?, string?)>();
    private readonly HashSet<(string? Context, string Text, string? PluralText)> texts = new HashSet<(string?, string, string?)>();
    private readonly Dictionary<string, string> byUri = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<(string Source, string Root)>> byClass = new Dictionary<string, List<(string, string)>>(StringComparer.Ordinal);
    private readonly List<(string Root, object[] Keys, string Source)> fingerprints = new List<(string, object[], string)>();
    private string? applicationRoot;

    /// <summary>
    /// Gets the number of entries.
    /// </summary>
    public int Count
    {
        get
        {
            lock (this.gate)
            {
                return this.entries.Count;
            }
        }
    }

    /// <summary>
    /// Declares a XAML file and how the run time recognises it.
    /// </summary>
    /// <param name="source">The assembly that registers it.</param>
    /// <param name="uri">The file's ms-appx URI, or <see langword="null"/>.</param>
    /// <param name="alternateUris">Other URIs WinUI reports for the file, such as the ms-resource form of a theme dictionary.</param>
    /// <param name="xClass">The file's x:Class, or <see langword="null"/>.</param>
    /// <param name="isApplication">Whether the file is App.xaml.</param>
    /// <param name="fingerprint">The keys of a theme dictionary (strings and types), or <see langword="null"/>.</param>
    /// <param name="file">The file's path in its project, which tells files apart that have neither a URI nor an x:Class.</param>
    /// <returns>The file's identity, for <see cref="Register"/>.</returns>
    public string Root(string source, string? uri, IReadOnlyList<string>? alternateUris, string? xClass, bool isApplication, object[]? fingerprint, string file)
    {
        // A URI is the same in every assembly that loads the file; an x:Class or a path is only unique within its assembly.
        var id = uri != null ? uri.ToUpperInvariant() : xClass != null ? "type:" + source + ":" + xClass : "file:" + source + ":" + file;
        lock (this.gate)
        {
            if (uri != null)
            {
                this.byUri[uri] = id;
            }

            if (alternateUris != null)
            {
                foreach (var alternateUri in alternateUris)
                {
                    this.byUri[alternateUri] = id;
                }
            }

            if (xClass != null)
            {
                if (!this.byClass.TryGetValue(xClass, out var roots))
                {
                    roots = new List<(string, string)>();
                    this.byClass.Add(xClass, roots);
                }

                roots.RemoveAll(x => string.Equals(x.Source, source, StringComparison.Ordinal));
                roots.Add((source, id));
            }

            if (isApplication)
            {
                this.applicationRoot = id;
            }

            if (fingerprint is { Length: > 0 })
            {
                this.fingerprints.Add((id, fingerprint, source));
            }
        }

        return id;
    }

    /// <summary>
    /// Registers the names of a text in a file.
    /// </summary>
    /// <param name="root">The file, from <see cref="Root"/>.</param>
    /// <param name="context">The context, or <see langword="null"/>.</param>
    /// <param name="text">The msgid.</param>
    /// <param name="pluralText">The msgid_plural, or <see langword="null"/>.</param>
    /// <param name="elementName">The x:Name the entry is for, or <see langword="null"/> for the file's default.</param>
    /// <param name="entry">The names.</param>
    public void Register(string root, string? context, string text, string? pluralText, string? elementName, ArgumentNameEntry entry)
    {
        var key = (root, context, text, pluralText, elementName);
        lock (this.gate)
        {
            this.texts.Add((context, text, pluralText));
            if (this.entries.TryGetValue(key, out var existing) && !existing.HasSameNames(entry))
            {
                // Two registrations of one file disagree (two assemblies with the same URI): neither is trusted.
                this.conflicts.Add(key);
                Trace.TraceWarning($"Sundew.GetText: two registrations of {root} name the arguments of \"{text}\" differently; its holes stay raw.");
                return;
            }

            this.entries[key] = entry;
        }
    }

    /// <summary>
    /// Determines whether some file has names for a text; only then is the file of a usage identified.
    /// </summary>
    /// <param name="context">The context, or <see langword="null"/>.</param>
    /// <param name="text">The msgid.</param>
    /// <param name="pluralText">The msgid_plural, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when some file has names for it.</returns>
    public bool Knows(string? context, string text, string? pluralText)
    {
        lock (this.gate)
        {
            return this.texts.Contains((context, text, pluralText));
        }
    }

    /// <summary>
    /// Finds a file by a URI that WinUI reports: IUriContext.BaseUri, FrameworkElement.BaseUri or ResourceDictionary.Source.
    /// </summary>
    /// <param name="uri">The URI.</param>
    /// <returns>The file, or <see langword="null"/> when no file with names has the URI.</returns>
    public string? FindByUri(string uri)
    {
        lock (this.gate)
        {
            return this.byUri.TryGetValue(uri, out var root) ? root : null;
        }
    }

    /// <summary>
    /// Finds a file by its x:Class: the root object's type or one of its base types, registered by the assembly that defines it, so two
    /// assemblies with the same class name are told apart.
    /// </summary>
    /// <param name="types">The full name and assembly name of the type and of its base types, most derived first.</param>
    /// <returns>The file, or <see langword="null"/>.</returns>
    public string? FindByClass(IEnumerable<(string TypeName, string? AssemblyName)> types)
    {
        lock (this.gate)
        {
            foreach (var (typeName, assemblyName) in types)
            {
                if (assemblyName is null || !this.byClass.TryGetValue(typeName, out var roots))
                {
                    continue;
                }

                foreach (var (source, root) in roots)
                {
                    if (string.Equals(source, assemblyName, StringComparison.Ordinal))
                    {
                        return root;
                    }
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Finds the file when IRootObjectProvider.RootObject threw: App.xaml for E_FAIL only (tightening 2), else unknown.
    /// </summary>
    /// <param name="hresult">The HRESULT of the exception.</param>
    /// <returns>The file, or <see langword="null"/>.</returns>
    public string? FindAfterRootObjectThrew(int hresult)
    {
        if (hresult != ApplicationRootObjectHResult)
        {
            return null;
        }

        lock (this.gate)
        {
            return this.applicationRoot;
        }
    }

    /// <summary>
    /// Finds a theme dictionary by its keys (tightening 1): it must hold as many entries as a fingerprint has keys, and every one of them;
    /// a subset does not match, and when several fingerprints match, the file is unknown. Only the fingerprints of the assembly whose
    /// extension asks are compared, so a dictionary loaded by XamlReader.Load with {sgt:Localize} is never taken for a library's
    /// Generic.xaml that uses the library's own {l:Localize}.
    /// </summary>
    /// <param name="count">The number of entries of the dictionary.</param>
    /// <param name="containsKey">Whether the dictionary has a key.</param>
    /// <param name="source">The assembly whose extension the usage is.</param>
    /// <returns>The file, or <see langword="null"/>.</returns>
    public string? FindByFingerprint(int count, Func<object, bool> containsKey, string source)
    {
        (string Root, object[] Keys, string Source)[] candidates;
        lock (this.gate)
        {
            candidates = this.fingerprints.ToArray();
        }

        string? match = null;
        foreach (var (root, keys, fingerprintSource) in candidates)
        {
            if (!string.Equals(fingerprintSource, source, StringComparison.Ordinal) || keys.Length != count || !ContainsAll(keys, containsKey))
            {
                continue;
            }

            if (match != null && !string.Equals(match, root, StringComparison.Ordinal))
            {
                return null;
            }

            match = root;
        }

        return match;
    }

    /// <summary>
    /// Finds the names of a text in a file: the entry for the element's x:Name when the file uses the text with different names, else the
    /// file's default.
    /// </summary>
    /// <param name="root">The file, or <see langword="null"/> when it is unknown.</param>
    /// <param name="context">The context, or <see langword="null"/>.</param>
    /// <param name="text">The msgid.</param>
    /// <param name="pluralText">The msgid_plural, or <see langword="null"/>.</param>
    /// <param name="elementName">The element's x:Name, or <see langword="null"/>.</param>
    /// <returns>The names, or <see langword="null"/>.</returns>
    public ArgumentNameEntry? Find(string? root, string? context, string text, string? pluralText, string? elementName)
    {
        if (root is null)
        {
            return null;
        }

        lock (this.gate)
        {
            if (!string.IsNullOrEmpty(elementName))
            {
                var named = (root, context, text, pluralText, elementName);
                if (this.entries.TryGetValue(named, out var byName) && !this.conflicts.Contains(named))
                {
                    return byName;
                }
            }

            var key = (root, context, text, pluralText, (string?)null);
            return this.entries.TryGetValue(key, out var entry) && !this.conflicts.Contains(key) ? entry : null;
        }
    }

    private static bool ContainsAll(object[] keys, Func<object, bool> containsKey)
    {
        foreach (var key in keys)
        {
            bool contains;
            try
            {
                contains = containsKey(key);
            }
            catch (Exception exception)
            {
                Trace.TraceInformation($"Sundew.GetText: reading a theme dictionary for {key} threw {exception.GetType().Name}.");
                return false;
            }

            if (!contains)
            {
                return false;
            }
        }

        return true;
    }
}
