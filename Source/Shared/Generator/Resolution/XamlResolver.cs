// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlResolver.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Resolution;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Sundew.GetText.Generator.Model;
using Sundew.GetText.Xaml.Generator.Model;
using Sundew.GetText.Xaml.Generator.Xaml;

/// <summary>
/// Decides which usages of the scanned XAML files are Sundew.GetText's, checks them, and decides what to emit.
/// </summary>
/// <remarks>
/// Works on equatable models only (no compilation), so an edit that changes neither the XAML nor the project facts reuses the result. The
/// checks of texts, names and counts need the XAML alone; only the targets that are translated once are resolved against the compilation, in
/// a step of their own (<see cref="OnceTargetResolver"/>).
/// </remarks>
internal static class XamlResolver
{
    /// <summary>
    /// Resolves.
    /// </summary>
    /// <param name="files">The scanned files.</param>
    /// <param name="onceTargets">The targets of the files whose text is translated once.</param>
    /// <param name="facts">The project facts.</param>
    /// <param name="options">The options.</param>
    /// <param name="dialect">The dialect.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result.</returns>
    public static XamlGenerationResult Resolve(ImmutableArray<XamlFileModel> files, EquatableArray<OnceTarget> onceTargets, XamlProjectFacts facts, XamlGeneratorOptions options, XamlDialect dialect, CancellationToken cancellationToken)
    {
        var report = !options.IsWpfTemporaryPass;
        if (!facts.HasRuntime || !options.Xaml)
        {
            return new XamlGenerationResult(facts, EquatableArray<DiagnosticInfo>.Empty, report, 0, 0, false, false, false);
        }

        var diagnostics = new List<DiagnosticInfo>();
        var emitExtensions = options.IsLibrary && options.Extensions && files.Length != 0;
        var emitLocalize = emitExtensions && facts.TakenLocalize is null;
        var emitPlural = emitExtensions && facts.TakenPlural is null;
        if (emitExtensions)
        {
            AddIfSet(diagnostics, facts.TakenLocalize);
            AddIfSet(diagnostics, facts.TakenPlural);
        }

        var onceByTarget = onceTargets.ToDictionary(x => x.Target);
        var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var usageCount = 0;
        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!seenPaths.Add(GetFullPath(file.FilePath)))
            {
                continue;
            }

            if (file.Error != null)
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.InvalidXaml, file.FilePath, file.ErrorLine, file.ErrorColumn, System.IO.Path.GetFileName(file.FilePath), file.Error));
                continue;
            }

            foreach (var usage in file.Usages)
            {
                var kind = Classify(usage.Extension, facts, emitLocalize, emitPlural, out var isBase);
                if (kind == ExtensionKind.None)
                {
                    continue;
                }

                usageCount++;
                if (isBase && emitExtensions)
                {
                    var name = kind == ExtensionKind.Plural ? ProjectFactsReader.PluralName : ProjectFactsReader.LocalizeName;
                    if (kind == ExtensionKind.Plural ? emitPlural : emitLocalize)
                    {
                        diagnostics.Add(DiagnosticInfo.At(Diagnostics.ApplicationExtensionInLibrary, file.FilePath, usage.Line, usage.Column, name, GetXmlNamespace(facts, dialect)));
                    }
                }

                XamlChecks.Check(file.FilePath, usage, kind, dialect, options.IsAot, diagnostics);
                if (usage.Target != null && onceByTarget.TryGetValue(usage.Target, out var once))
                {
                    XamlChecks.CheckOnceTarget(file.FilePath, usage, once, dialect, diagnostics);
                }
            }
        }

        return new XamlGenerationResult(
            facts,
            new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutableArray()),
            report,
            seenPaths.Count,
            usageCount,
            emitLocalize,
            emitPlural,
            options.IsApplication && facts.HasModuleInitializer);
    }

    private static ExtensionKind Classify(XamlTypeName extension, XamlProjectFacts facts, bool emitLocalize, bool emitPlural, out bool isBase)
    {
        isBase = false;
        if (XamlNamespaces.IsSundewGetText(extension.XmlNamespace))
        {
            isBase = true;
            return extension.Name switch
            {
                "Localize" or "LocalizeExtension" => ExtensionKind.Localize,
                "Plural" or "PluralExtension" => ExtensionKind.Plural,
                _ => ExtensionKind.None,
            };
        }

        // The library's own {l:Localize} and {l:Plural} are generated by this run.
        if (XamlNamespaces.GetClrNamespace(extension.XmlNamespace) != facts.Namespace.Replace("@", string.Empty))
        {
            return ExtensionKind.None;
        }

        return extension.Name switch
        {
            ProjectFactsReader.LocalizeName when emitLocalize => ExtensionKind.Localize,
            ProjectFactsReader.PluralName when emitPlural => ExtensionKind.Plural,
            _ => ExtensionKind.None,
        };
    }

    private static string GetXmlNamespace(XamlProjectFacts facts, XamlDialect dialect)
    {
        var clrNamespace = facts.Namespace.Replace("@", string.Empty);
        return dialect == XamlDialect.Avalonia ? "using:" + clrNamespace : "clr-namespace:" + clrNamespace;
    }

    private static void AddIfSet(List<DiagnosticInfo> diagnostics, DiagnosticInfo? diagnostic)
    {
        if (diagnostic != null)
        {
            diagnostics.Add(diagnostic);
        }
    }

    private static string GetFullPath(string path)
    {
        try
        {
            return System.IO.Path.GetFullPath(path);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or System.IO.PathTooLongException or System.Security.SecurityException)
        {
            return path;
        }
    }
}
