// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WinUIResolver.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Resolution;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Sundew.GetText.Generator.Model;
using Sundew.GetText.Internal;
using Sundew.GetText.WinUI.Generator.Model;
using Sundew.GetText.WinUI.Generator.Xaml;

/// <summary>
/// Resolves the scanned XAML files against the compilation: the property table, the argument names per file and the diagnostics.
/// </summary>
/// <remarks>Reruns on every compilation change; its result is equatable, so the source output is skipped when nothing changed.</remarks>
internal static class WinUIResolver
{
    private const string MsAppxPrefix = "ms-appx:///";
    private const string MsResourcePrefix = "ms-resource:///Files/";
    private static readonly char[] Braces = { '{', '}' };

    /// <summary>
    /// Resolves.
    /// </summary>
    /// <param name="files">The scanned files.</param>
    /// <param name="facts">The project facts.</param>
    /// <param name="options">The options.</param>
    /// <param name="compilation">The compilation.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result.</returns>
    public static WinUIGenerationResult Resolve(ImmutableArray<XamlFileScan> files, ProjectFacts facts, WinUIGeneratorOptions options, Compilation compilation, CancellationToken cancellationToken)
    {
        var diagnostics = new List<DiagnosticInfo>();
        if (!facts.HasRuntime || !options.Xaml)
        {
            return Empty(facts);
        }

        var resolver = new TypeResolver(compilation);
        var localize = compilation.GetTypeByMetadataName(ProjectFactsReader.LocalizeExtensionName);
        var plural = compilation.GetTypeByMetadataName(ProjectFactsReader.PluralExtensionName);
        var emitExtensions = options.IsLibrary && options.Extensions && files.Length != 0;
        if (emitExtensions)
        {
            AddTaken(diagnostics, compilation, facts.TakenLocalize, ProjectFactsReader.LocalizeName);
            AddTaken(diagnostics, compilation, facts.TakenPlural, ProjectFactsReader.PluralName);
        }

        var properties = new PropertyTableBuilder(resolver, diagnostics);
        var names = new NameTableBuilder(compilation, resolver, diagnostics);
        var roots = new Dictionary<string, (XamlFileScan File, string FullPath)>(StringComparer.Ordinal);
        var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenUris = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var usageCount = 0;
        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var fullPath = GetFullPath(file.FilePath);

            // The same file can be in AdditionalFiles twice (Uno adds @(Page) itself).
            if (!seenPaths.Add(fullPath))
            {
                continue;
            }

            if (file.Error != null)
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.InvalidXaml, file.FilePath, file.ErrorLine, file.ErrorColumn, System.IO.Path.GetFileName(file.FilePath), file.Error));
                continue;
            }

            if (file.Uri != null)
            {
                if (seenUris.TryGetValue(file.Uri, out var other))
                {
                    diagnostics.Add(DiagnosticInfo.At(Diagnostics.SameUri, file.FilePath, 1, 1, file.FilePath, other, file.Uri));
                }
                else
                {
                    seenUris.Add(file.Uri, file.FilePath);
                }
            }

            var rootId = file.Uri?.ToUpperInvariant() ?? (file.Root?.XClass != null ? "type:" + file.Root.XClass : "file:" + fullPath);
            roots[rootId] = (file, GetProjectPath(fullPath, options.ProjectDirectory));
            var isLibraryThemeDictionary = options.IsLibrary && GetFingerprint(file.Root, resolver).Any();
            foreach (var element in file.Elements)
            {
                var texts = new List<TextUsage>();
                foreach (var usage in element.Usages)
                {
                    var kind = Classify(usage.Extension, resolver, localize, plural, facts, emitExtensions, out var isBase);
                    if (kind == ExtensionKind.None)
                    {
                        continue;
                    }

                    usageCount++;
                    var text = usage.ParseError is null && usage.Values?.Text is { Length: > 0 } ? NameTableBuilder.CreateTextUsage(usage, kind) : null;
                    if (text != null)
                    {
                        FormatChecks.Check(file.FilePath, text, diagnostics);
                        if (kind == ExtensionKind.Plural && usage.Values!.NullText is { } nullText && nullText.IndexOfAny(Braces) >= 0)
                        {
                            diagnostics.Add(DiagnosticInfo.At(Diagnostics.BracesInNullText, file.FilePath, usage.Line, usage.Column, nullText, text.Where));
                        }

                        if (usage.Kind == UsageKind.SetterValue && text.Layout == Sundew.GetText.Internal.NamedLayout.Named)
                        {
                            diagnostics.Add(DiagnosticInfo.At(Diagnostics.NamedTextInSetter, file.FilePath, usage.Line, usage.Column, text.Where, string.Join(", ", text.Names.Select(x => "{" + x + "}"))));
                        }
                        else if (isLibraryThemeDictionary && isBase && text.Layout == Sundew.GetText.Internal.NamedLayout.Named && element.ElementArguments.Count == 0)
                        {
                            var name = kind == ExtensionKind.Plural ? ProjectFactsReader.PluralName : ProjectFactsReader.LocalizeName;
                            diagnostics.Add(DiagnosticInfo.At(Diagnostics.ApplicationExtensionInThemeDictionary, file.FilePath, usage.Line, usage.Column, name, text.Where));
                        }
                    }

                    if (CheckUsage(file.FilePath, element, usage, kind, isBase, text, options, facts, emitExtensions, diagnostics))
                    {
                        properties.Add(file.FilePath, usage);
                        if (text != null && usage.Kind != UsageKind.SetterValue)
                        {
                            texts.Add(text);
                        }
                    }
                }

                if (texts.Count != 0)
                {
                    names.AddElement(file.FilePath, rootId, element, texts);
                }
            }
        }

        properties.AddAttributes(compilation, cancellationToken);
        var nameRoots = new List<NameRoot>();
        foreach (var pair in names.Build().OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            if (pair.Value.Count == 0)
            {
                continue;
            }

            var (file, projectPath) = roots[pair.Key];
            nameRoots.Add(new NameRoot(
                file.Uri,
                ToArray(GetAlternateUris(file.Uri)),
                file.Root?.XClass,
                file.IsApplication,
                ToArray(GetFingerprint(file.Root, resolver)),
                projectPath,
                ToArray(pair.Value)));
        }

        return new WinUIGenerationResult(
            facts,
            ToArray(properties.GetEntries()),
            ToArray(nameRoots),
            ToArray(diagnostics),
            seenPaths.Count,
            usageCount,
            emitExtensions,
            options.IsApplication && facts.HasModuleInitializer);
    }

    private static WinUIGenerationResult Empty(ProjectFacts facts)
    {
        return new WinUIGenerationResult(facts, EquatableArray<PropertyEntry>.Empty, EquatableArray<NameRoot>.Empty, EquatableArray<DiagnosticInfo>.Empty, 0, 0, false, false);
    }

    private static ExtensionKind Classify(XamlTypeName extension, TypeResolver resolver, INamedTypeSymbol? localize, INamedTypeSymbol? plural, ProjectFacts facts, bool emitExtensions, out bool isBase)
    {
        isBase = false;
        var type = resolver.ResolveExtension(extension);
        if (type != null)
        {
            if (TypeResolver.DerivesFrom(type, plural))
            {
                isBase = SymbolEqualityComparer.Default.Equals(type, plural);
                return ExtensionKind.Plural;
            }

            if (TypeResolver.DerivesFrom(type, localize))
            {
                isBase = SymbolEqualityComparer.Default.Equals(type, localize);
                return ExtensionKind.Localize;
            }

            return ExtensionKind.None;
        }

        // The library's own {l:Localize} and {l:Plural} are generated by this run, so the compilation does not have them yet.
        if (!emitExtensions || XamlNamespaces.GetClrNamespace(extension.XmlNamespace) != facts.Namespace.Replace("@", string.Empty))
        {
            return ExtensionKind.None;
        }

        if ((extension.Name == ProjectFactsReader.LocalizeName || extension.Name == ProjectFactsReader.LocalizeName + "Extension") && facts.TakenLocalize is null)
        {
            return ExtensionKind.Localize;
        }

        if ((extension.Name == ProjectFactsReader.PluralName || extension.Name == ProjectFactsReader.PluralName + "Extension") && facts.TakenPlural is null)
        {
            return ExtensionKind.Plural;
        }

        return ExtensionKind.None;
    }

    private static bool CheckUsage(string filePath, XamlElementScan element, ExtensionUsage usage, ExtensionKind kind, bool isBase, TextUsage? text, WinUIGeneratorOptions options, ProjectFacts facts, bool emitExtensions, List<DiagnosticInfo> diagnostics)
    {
        if (usage.ParseError != null)
        {
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.InvalidMarkup, filePath, usage.Line, usage.Column, Describe(usage), usage.ParseError));
            return false;
        }

        if (kind == ExtensionKind.Plural && usage.Values is { HasValue: true })
        {
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.InvalidMarkup, filePath, usage.Line, usage.Column, Describe(usage), "a plural has no Value; set sgt:Localizations.Count on the element for the number, or, for a finished plural from C#, " + WrittenText.PluralFromCode));
            return false;
        }

        if (usage.Values != null)
        {
            foreach (var bound in usage.Values.BoundProperties)
            {
                var equals = bound.IndexOf('=');
                var property = bound.Substring(0, equals);
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.BindingInExtension, filePath, usage.Line, usage.Column, bound.Substring(equals + 1), usage.Extension.Name, property.Length == 0 ? string.Empty : "." + property, DescribeBinding(kind, property)));
            }

            CheckConverter(filePath, element, usage, kind, usage.Values, diagnostics);
        }

        if (isBase && emitExtensions && options.IsLibrary)
        {
            var name = kind == ExtensionKind.Plural ? ProjectFactsReader.PluralName : ProjectFactsReader.LocalizeName;
            if ((kind == ExtensionKind.Plural ? facts.TakenPlural : facts.TakenLocalize) is null)
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.ApplicationExtensionInLibrary, filePath, usage.Line, usage.Column, name, facts.Namespace.Replace("@", string.Empty)));
            }
        }

        if (usage.Kind != UsageKind.Nested)
        {
            return usage.Kind != UsageKind.SetterValue;
        }

        var outerIsBinding = usage.Outer is { } outer && outer.XmlNamespace == XamlNamespaces.Presentation && outer.Name == "Binding";
        if (outerIsBinding && usage.OuterProperty == "Source")
        {
            // {Binding Source={sgt:Localize ...}} is supported, except in a Setter.
            if (usage.InSetter)
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.BindingInSetter, filePath, usage.Line, usage.Column, usage.Extension.Name));
            }
            else
            {
                var count = diagnostics.Count;
                CheckSource(filePath, element, usage, kind, text, diagnostics);
                if (diagnostics.Count == count && kind == ExtensionKind.Localize && usage.Values is { HasConverter: true, BoundProperties.Count: 0 })
                {
                    diagnostics.Add(DiagnosticInfo.At(Diagnostics.ConverterWithoutValue, filePath, usage.Line, usage.Column, "{" + usage.Extension.Name + "}", "as the Source of a binding it gets no Value of its element", "set the property to {" + usage.Extension.Name + " ...} itself"));
                }
            }

            return false;
        }

        diagnostics.Add(DiagnosticInfo.At(Diagnostics.NestedExtension, filePath, usage.Line, usage.Column, usage.Extension.Name, usage.Outer?.Name ?? "?"));
        return false;
    }

    private static string DescribeBinding(ExtensionKind kind, string property)
    {
        var consequence = property.Length == 0 ? "does not work" : "compiles but fails at startup";
        return property switch
        {
            "" or "Text" or "PluralText" => consequence + ": " + WrittenText.DescribeBound(kind == ExtensionKind.Plural, property),
            "Context" or "Domain" or "NullText" => consequence + ": " + property + " takes a written text and cannot be bound",
            "Count" => consequence + "; bind sgt:Localizations.Count on the element instead",
            _ => consequence + "; put bound values on sgt:Localizations.Value or ArgumentN",
        };
    }

    private static string Describe(ExtensionUsage usage)
    {
        return "{" + usage.Extension.Name + "}" + (usage.PropertyName.Length == 0 ? string.Empty : " on '" + usage.PropertyName + "'");
    }

    private static void CheckConverter(string filePath, XamlElementScan element, ExtensionUsage usage, ExtensionKind kind, ExtensionValues values, List<DiagnosticInfo> diagnostics)
    {
        var extension = "{" + usage.Extension.Name + "}";
        if (kind == ExtensionKind.Plural)
        {
            const string Advice = "the x:Bind of sgt:Localizations.Count";
            if (values.HasConverter)
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.ConverterOnPlural, filePath, usage.Line, usage.Column, extension, "Converter", Advice));
            }

            if (values.HasConverterParameter)
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.ConverterOnPlural, filePath, usage.Line, usage.Column, extension, "ConverterParameter", Advice));
            }

            return;
        }

        if (values.HasConverterParameter && !values.HasConverter)
        {
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.ConverterParameterWithoutConverter, filePath, usage.Line, usage.Column, extension));
        }

        // Not nested, which CheckSource and SGT3103 cover.
        if (values.HasConverter && usage.Kind != UsageKind.Nested && GetUnusedValue(element, usage, values) is { } unused)
        {
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.ConverterWithoutValue, filePath, usage.Line, usage.Column, extension, unused.Reason, unused.Advice));
        }
    }

    private static (string Reason, string Advice)? GetUnusedValue(XamlElementScan element, ExtensionUsage usage, ExtensionValues values)
    {
        // In a Setter the styled elements set the Value and the arguments, so only the text is checked there.
        var isSetter = usage.Kind == UsageKind.SetterValue;
        if (!isSetter && !element.Arguments.Any(x => x.Index == ArgumentUse.ValueIndex))
        {
            return ("<" + element.Type.Name + "> sets no sgt:Localizations.Value", "set sgt:Localizations.Value on the element");
        }

        if (string.IsNullOrEmpty(values.Text) || values.TextIsMarkup)
        {
            return null;
        }

        // The run time converts the Value only where {0} takes it (LocalizationRequest): a numbered text with a hole, or a named one with {0},
        // when no argument 0 is set. A misplaced text is reported by the format checks.
        var names = new List<string>();
        var layout = NamedHoles.GetArgumentNames(values.Text!, null, names);
        if (layout is not (NamedLayout.Numbered or NamedLayout.Named))
        {
            return null;
        }

        if (layout == NamedLayout.Numbered ? names.Count == 0 : !names.Any(x => NamedHoles.TryParseIndex(x, out var number) && number == 0))
        {
            return ("its text '" + values.Text + "' has no {0} that shows sgt:Localizations.Value", "add {0} to the text, or remove the text to show the Value alone");
        }

        return !isSetter && element.Arguments.Any(x => x.Index == 0 && x.Owner.Name == "Localizations")
            ? ("sgt:Localizations.Argument0 of <" + element.Type.Name + "> fills {0} instead of the Value", "remove Argument0, or the Value and the Converter")
            : null;
    }

    private static void CheckSource(string filePath, XamlElementScan element, ExtensionUsage usage, ExtensionKind kind, TextUsage? text, List<DiagnosticInfo> diagnostics)
    {
        // The Source of a binding is translated without an element (XamlProvider.ProvideBindingSource), so the element's count, arguments and
        // Value never reach it: a plural shows nothing or its NullText, a numbered hole shows empty, a named hole as written (tester P11).
        if (usage.Values is not { } values || values.BoundProperties.Any(x => x.StartsWith("Text=", StringComparison.Ordinal) || x.StartsWith("=", StringComparison.Ordinal)))
        {
            // A binding in the extension is SGT3009 already.
            return;
        }

        string what;
        string missing;
        string consequence;
        if (kind == ExtensionKind.Plural)
        {
            // No plural Source ever gets a count, whatever its Text is.
            what = values.TextIsMarkup ? "with a Text from a markup extension" : text is null ? "without a Text" : "with " + text.Where;
            missing = text != null && HasArgumentHoles(element, text) ? "count or arguments" : "count";
            consequence = "it shows nothing, or its NullText, whatever the count";
        }
        else if (values.TextIsMarkup)
        {
            // The text is not known, so whether it has holes is not either.
            return;
        }
        else if (text is null)
        {
            what = "without a Text";
            missing = "Value";
            consequence = "it shows nothing";
        }
        else if (text.Names.Count != 0)
        {
            what = "with " + text.Where;
            missing = "arguments";
            consequence = DescribeHoles(text);
        }
        else
        {
            // A constant text: the supported case of a binding's Source.
            return;
        }

        diagnostics.Add(DiagnosticInfo.At(Diagnostics.ElementValuesOnLocalizedSource, filePath, usage.Line, usage.Column, usage.Extension.Name, what, missing, usage.Element?.Name ?? "?", consequence));
    }

    private static bool HasArgumentHoles(XamlElementScan element, TextUsage text)
    {
        // The count fills one hole of a plural: Count=<name>, otherwise {0} of a numbered text, or the name derived from the element's
        // sgt:Localizations.Count in a named one. Any other hole needs an argument.
        var countHole = text.Usage.Values!.Count
            ?? (text.Layout == Sundew.GetText.Internal.NamedLayout.Numbered
                ? "0"
                : element.Arguments.FirstOrDefault(x => x.Index == ArgumentUse.CountIndex && x.Owner.Name == "Localizations")?.DerivedName);
        return text.Names.Any(x => !string.Equals(x, countHole, StringComparison.Ordinal));
    }

    private static string DescribeHoles(TextUsage text)
    {
        // A numbered text is formatted without arguments, which leaves its holes empty (tester H1, P11); in a named one every hole stays raw.
        var holes = text.Names.Distinct(StringComparer.Ordinal).Select(x => "{" + x + "}").ToList();
        return string.Join(", ", holes) + (holes.Count == 1 ? " shows " : " show ") + (text.Layout == Sundew.GetText.Internal.NamedLayout.Numbered ? "empty" : "as written");
    }

    private static void AddTaken(List<DiagnosticInfo> diagnostics, Compilation compilation, string? taken, string name)
    {
        if (taken is null)
        {
            return;
        }

        var type = compilation.Assembly.GetTypeByMetadataName(taken);
        diagnostics.Add(DiagnosticInfo.Create(Diagnostics.ExtensionNameTaken, type?.Locations.FirstOrDefault(), taken, name));
    }

    private static IEnumerable<string> GetAlternateUris(string? uri)
    {
        // Outside templates WinUI reports a theme file (Themes/Generic.xaml) as ms-resource:///Files/<PriIndexName>/<path in lower case>.
        if (uri is null || !uri.StartsWith(MsAppxPrefix, StringComparison.OrdinalIgnoreCase))
        {
            yield break;
        }

        var path = uri.Substring(MsAppxPrefix.Length).ToLowerInvariant();
        if (path.StartsWith("themes/", StringComparison.Ordinal) || path.Contains("/themes/"))
        {
            yield return MsResourcePrefix + path;
        }
    }

    private static IEnumerable<string> GetFingerprint(XamlRootInfo? root, TypeResolver resolver)
    {
        // A theme dictionary is loaded without Source; the run time recognises it by its keys, only when the count of its entries matches.
        if (root is null || !root.IsDictionary || root.XClass != null || !root.IsFingerprintComplete)
        {
            return Array.Empty<string>();
        }

        var fingerprint = root.Keys.Select(x => SymbolDisplay.FormatLiteral(x, true)).ToList();
        foreach (var typeName in root.StyleTargetTypes)
        {
            var type = resolver.Resolve(typeName);
            if (type is null)
            {
                return Array.Empty<string>();
            }

            fingerprint.Add("typeof(" + type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + ")");
        }

        return fingerprint;
    }

    private static string GetProjectPath(string fullPath, string projectDirectory)
    {
        // What tells files apart at run time when they have neither a URI nor an x:Class: the path in the project, never the machine's path.
        if (projectDirectory.Length != 0)
        {
            var directory = GetFullPath(projectDirectory).TrimEnd('\\', '/') + System.IO.Path.DirectorySeparatorChar;
            if (fullPath.StartsWith(directory, StringComparison.OrdinalIgnoreCase))
            {
                return fullPath.Substring(directory.Length).Replace('\\', '/');
            }
        }

        return System.IO.Path.GetFileName(fullPath) + "#" + StableHash(fullPath.ToUpperInvariant()).ToString("x8", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static uint StableHash(string text)
    {
        // FNV-1a, so the generated code is the same in every build of the same project.
        var hash = 2166136261u;
        foreach (var character in text)
        {
            hash = unchecked((hash ^ character) * 16777619u);
        }

        return hash;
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

    private static EquatableArray<T> ToArray<T>(IEnumerable<T> items)
        where T : IEquatable<T>
    {
        return new EquatableArray<T>(items.ToImmutableArray());
    }
}
