// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NameTableBuilder.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Resolution;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Sundew.GetText.Generator.Model;
using Sundew.GetText.Internal;
using Sundew.GetText.WinUI.Generator.Model;

/// <summary>
/// Builds the argument names of each XAML file (route 1) and checks them (SGT3002 to SGT3007, SGT3011).
/// </summary>
/// <remarks>
/// The table of a file maps (context, text, plural text) to the name of each Localizations.ArgumentN, derived from its binding path. Where one
/// file uses a text with different names, the entries are split by x:Name (SGT3007 when that does not tell them apart). Usages with errors stay
/// out of the table.
/// </remarks>
internal sealed class NameTableBuilder
{
    private const string LocalizationsName = "Sundew.GetText.Localizations";
    private const string ArgName = "Sundew.GetText.Arg";

    private readonly TypeResolver resolver;
    private readonly List<DiagnosticInfo> diagnostics;
    private readonly INamedTypeSymbol? localizations;
    private readonly INamedTypeSymbol? arg;
    private readonly List<Candidate> candidates = new List<Candidate>();

    /// <summary>
    /// Initializes a new instance of the <see cref="NameTableBuilder"/> class.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="resolver">The type resolver.</param>
    /// <param name="diagnostics">The diagnostics to add to.</param>
    public NameTableBuilder(Compilation compilation, TypeResolver resolver, List<DiagnosticInfo> diagnostics)
    {
        this.resolver = resolver;
        this.diagnostics = diagnostics;
        this.localizations = compilation.GetTypeByMetadataName(LocalizationsName);
        this.arg = compilation.GetTypeByMetadataName(ArgName);
    }

    /// <summary>
    /// Creates a text usage, reading the names of its text.
    /// </summary>
    /// <param name="usage">The usage.</param>
    /// <param name="kind">The kind.</param>
    /// <returns>The text usage.</returns>
    public static TextUsage CreateTextUsage(ExtensionUsage usage, ExtensionKind kind)
    {
        var names = new List<string>();
        var pluralText = kind == ExtensionKind.Plural ? usage.Values!.PluralText ?? string.Empty : null;
        var layout = NamedHoles.GetArgumentNames(usage.Values!.Text!, pluralText, names);
        return new TextUsage(usage, kind, layout, names);
    }

    /// <summary>
    /// Checks the usages of an element and collects its table entries.
    /// </summary>
    /// <param name="filePath">The XAML file.</param>
    /// <param name="rootId">The identity of the file.</param>
    /// <param name="element">The element.</param>
    /// <param name="texts">The usages with a text on the element.</param>
    public void AddElement(string filePath, string rootId, XamlElementScan element, IReadOnlyList<TextUsage> texts)
    {
        var checkedFrom = this.diagnostics.Count;
        var attached = element.Arguments.Where(x => x.Index >= 0 && this.IsLocalizations(x.Owner)).OrderBy(x => x.Index).ToList();
        var count = element.Arguments.FirstOrDefault(x => x.Index == ArgumentUse.CountIndex && this.IsLocalizations(x.Owner));
        var elementForm = element.ElementArguments.Where(x => this.IsLocalizations(x.Owner) && (this.arg is null || SymbolEqualityComparer.Default.Equals(this.resolver.Resolve(x.Type), this.arg))).ToList();
        foreach (var text in texts.Where(x => x.Kind == ExtensionKind.Plural))
        {
            this.CheckCount(filePath, text, count);
        }

        var named = texts.Where(x => x.Layout == NamedLayout.Named).ToList();
        if (named.Count == 0 && elementForm.Count == 0)
        {
            return;
        }

        var where = string.Join(", ", texts.Select(x => x.Where));
        var holes = named.SelectMany(x => x.Names).Where(x => !IsNumber(x)).Distinct(StringComparer.Ordinal).ToList();
        var unnamed = 0;
        var all = new List<(string Name, bool Derived, int Line, int Column, string What)>();
        foreach (var argument in elementForm)
        {
            if (argument.Name is null)
            {
                this.diagnostics.Add(DiagnosticInfo.At(Diagnostics.ArgumentWithoutName, filePath, argument.Line, argument.Column, "<" + argument.Type.Name + ">", where, "it has no literal Name"));
                continue;
            }

            all.Add((argument.Name, false, argument.Line, argument.Column, "<" + argument.Type.Name + " Name=\"" + argument.Name + "\">"));
        }

        var names = new string[attached.Count == 0 ? 0 : attached.Max(x => x.Index) + 1];
        for (var index = 0; index < names.Length; index++)
        {
            names[index] = string.Empty;
        }

        foreach (var argument in attached)
        {
            var what = argument.Owner.Name + "." + argument.Member + "=\"" + argument.RawValue + "\"";
            if (argument.DerivedName is null)
            {
                unnamed++;
                this.diagnostics.Add(DiagnosticInfo.At(Diagnostics.ArgumentWithoutName, filePath, argument.Line, argument.Column, what, where, argument.DeriveError ?? "no name"));
                continue;
            }

            names[argument.Index] = argument.DerivedName;
            all.Add((argument.DerivedName, true, argument.Line, argument.Column, what));
        }

        var firstByName = new Dictionary<string, (string Name, bool Derived, int Line, int Column, string What)>(StringComparer.Ordinal);
        foreach (var argument in all)
        {
            if (firstByName.TryGetValue(argument.Name, out var first))
            {
                var descriptor = first.Derived && argument.Derived ? Diagnostics.SameDerivedName : Diagnostics.SameName;
                this.diagnostics.Add(DiagnosticInfo.At(descriptor, filePath, argument.Line, argument.Column, argument.What, first.What, argument.Name, where));
                continue;
            }

            firstByName[argument.Name] = argument;
            if (!holes.Contains(argument.Name))
            {
                var holeList = holes.Count == 0 ? "no names" : string.Join(", ", holes.Select(x => "{" + x + "}"));
                this.diagnostics.Add(DiagnosticInfo.At(Diagnostics.ArgumentNotInText, filePath, argument.Line, argument.Column, argument.What, argument.Name, where, holeList));
            }
        }

        var countName = count?.DerivedName;
        if (unnamed == 0)
        {
            // When an argument has no name (SGT3006), a missing name is most likely that argument's, and SGT3006 already says what to do.
            foreach (var text in named)
            {
                foreach (var hole in text.Names)
                {
                    if (!IsNumber(hole) && !firstByName.ContainsKey(hole) && !string.Equals(hole, countName, StringComparison.Ordinal))
                    {
                        this.diagnostics.Add(DiagnosticInfo.At(Diagnostics.NameWithoutArgument, filePath, text.Usage.Line, text.Usage.Column, hole, text.Where, element.Type.Name));
                    }
                }
            }
        }

        if (this.HasErrorsFrom(checkedFrom) || (attached.Count == 0 && countName is null))
        {
            return;
        }

        foreach (var text in named)
        {
            this.candidates.Add(new Candidate(rootId, filePath, text, element.ElementName, names, countName));
        }
    }

    /// <summary>
    /// Builds the entries of each file, splitting by x:Name where a file uses a text with different names.
    /// </summary>
    /// <returns>The entries by file identity.</returns>
    public Dictionary<string, List<NameEntry>> Build()
    {
        var byRoot = new Dictionary<string, List<NameEntry>>(StringComparer.Ordinal);
        foreach (var group in this.candidates.GroupBy(x => (x.RootId, x.Text.Context, x.Text.Text, x.Text.PluralText)))
        {
            if (!byRoot.TryGetValue(group.Key.RootId, out var entries))
            {
                entries = new List<NameEntry>();
                byRoot[group.Key.RootId] = entries;
            }

            if (group.Select(x => x.Key).Distinct(StringComparer.Ordinal).Count() == 1)
            {
                entries.Add(CreateEntry(group.First(), null, group));
                continue;
            }

            foreach (var byName in group.GroupBy(x => x.ElementName))
            {
                if (byName.Select(x => x.Key).Distinct(StringComparer.Ordinal).Count() > 1)
                {
                    var list = string.Join(" vs ", group.Select(x => "[" + x.Key + "] at line " + x.Text.Usage.Line + (x.ElementName is null ? string.Empty : " x:Name=" + x.ElementName)));
                    var advice = byName.Key is null
                        ? "give the elements an x:Name (the table then keys on it), use the same argument order, or use the element form"
                        : "x:Name '" + byName.Key + "' does not tell them apart; rename one, or use the element form";
                    foreach (var candidate in byName)
                    {
                        this.diagnostics.Add(DiagnosticInfo.At(Diagnostics.DifferentNamesInFile, candidate.FilePath, candidate.Text.Usage.Line, candidate.Text.Usage.Column, candidate.Text.Where, list, advice));
                    }

                    continue;
                }

                entries.Add(CreateEntry(byName.First(), byName.Key, byName));
            }
        }

        return byRoot;
    }

    private static NameEntry CreateEntry(Candidate candidate, string? elementName, IEnumerable<Candidate> usages)
    {
        var origin = string.Join(", ", usages.Select(x => System.IO.Path.GetFileName(x.FilePath) + ":" + x.Text.Usage.Line));
        return new NameEntry(candidate.Text.Context, candidate.Text.Text, candidate.Text.PluralText, elementName, new EquatableArray<string>(candidate.Names.ToImmutableArray()), candidate.CountName, origin);
    }

    private static bool IsNumber(string name)
    {
        return name.Length != 0 && name.All(x => x >= '0' && x <= '9');
    }

    private void CheckCount(string filePath, TextUsage text, ArgumentUse? count)
    {
        var countName = text.Usage.Values!.Count;
        if (countName is null)
        {
            if (count is null)
            {
                this.diagnostics.Add(DiagnosticInfo.At(Diagnostics.PluralWithoutCount, filePath, text.Usage.Line, text.Usage.Column, text.Where, "has no count; set sgt:Localizations.Count on the element, or Count=<argument name>"));
            }

            return;
        }

        if (!text.Names.Contains(countName))
        {
            var names = text.Names.Count == 0 ? "no names" : string.Join(", ", text.Names.Select(x => "{" + x + "}"));
            this.diagnostics.Add(DiagnosticInfo.At(Diagnostics.PluralWithoutCount, filePath, text.Usage.Line, text.Usage.Column, text.Where, "has Count='" + countName + "', which names no argument of the text (it has " + names + ")"));
        }
    }

    private bool IsLocalizations(XamlTypeName owner)
    {
        return this.localizations != null && SymbolEqualityComparer.Default.Equals(this.resolver.Resolve(owner), this.localizations);
    }

    private bool HasErrorsFrom(int start)
    {
        // Only the diagnostics this element added: counting the whole list for every element was quadratic in large projects.
        for (var index = start; index < this.diagnostics.Count; index++)
        {
            if (Diagnostics.Get(this.diagnostics[index].Id).DefaultSeverity == DiagnosticSeverity.Error)
            {
                return true;
            }
        }

        return false;
    }

    private sealed class Candidate
    {
        public Candidate(string rootId, string filePath, TextUsage text, string? elementName, string[] names, string? countName)
        {
            this.RootId = rootId;
            this.FilePath = filePath;
            this.Text = text;
            this.ElementName = elementName;
            this.Names = names;
            this.CountName = countName;
            this.Key = string.Join(",", names.Select(x => x.Length == 0 ? "-" : x)) + "|" + countName;
        }

        public string RootId { get; }

        public string FilePath { get; }

        public TextUsage Text { get; }

        public string? ElementName { get; }

        public string[] Names { get; }

        public string? CountName { get; }

        public string Key { get; }
    }
}
