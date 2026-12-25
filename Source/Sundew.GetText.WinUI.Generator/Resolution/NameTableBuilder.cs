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
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Sundew.GetText.Generator.Model;
using Sundew.GetText.Internal;
using Sundew.GetText.WinUI.Generator.Model;
using Sundew.GetText.WinUI.Generator.Xaml;

/// <summary>
/// Builds the argument names of each XAML file and checks them (SGT3002 to SGT3007, SGT3011, SGT3025).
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
            this.CheckCount(filePath, element, text, attached, elementForm, count);
        }

        this.CheckNumbers(filePath, element, texts, attached, elementForm, count);
        var named = texts.Where(x => x.Layout == NamedLayout.Named).ToList();
        if (named.Count == 0 && elementForm.Count == 0)
        {
            return;
        }

        var where = string.Join(", ", texts.Select(x => x.Where));
        var holes = named.SelectMany(x => x.Names).Distinct(StringComparer.Ordinal).ToList();
        var mayBeNamed = elementForm.Any(x => x.HasUnknownName);
        var all = new List<(string Name, bool Derived, bool FillsByNumber, int Line, int Column, string What)>();
        foreach (var argument in elementForm)
        {
            if (argument.Name is null)
            {
                var (reason, consequence) = argument.HasUnknownName
                    ? ("its Placeholder is not a text", "the build cannot check which hole it fills; write the name as a text, as in <sgt:Arg Placeholder=\"...\" Value=\"...\"/>")
                    : ("it has no Placeholder", "it fills no hole, so name it with <sgt:Arg Placeholder=\"...\" Value=\"...\"/>");
                this.diagnostics.Add(DiagnosticInfo.At(Diagnostics.ArgumentWithoutName, filePath, argument.Line, argument.Column, "<" + argument.Type.Name + ">", where, reason, consequence));
                continue;
            }

            all.Add((argument.Name, false, false, argument.Line, argument.Column, "<" + argument.Type.Name + " Placeholder=\"" + argument.Name + "\">"));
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
                var number = argument.Index.ToString(CultureInfo.InvariantCulture);
                mayBeNamed |= !named.Any(x => FillsByNumber(x, argument.Index, elementForm));
                this.diagnostics.Add(DiagnosticInfo.At(Diagnostics.ArgumentWithoutName, filePath, argument.Line, argument.Column, what, where, argument.DeriveError ?? "no name", "it fills only the hole {" + number + "}, and a named hole without its argument stays visible, so name it with <sgt:Arg Placeholder=\"...\" Value=\"...\"/>"));
                continue;
            }

            names[argument.Index] = argument.DerivedName;
            all.Add((argument.DerivedName, true, texts.Any(x => FillsByNumber(x, argument.Index, elementForm)), argument.Line, argument.Column, what));
        }

        var firstByName = new Dictionary<string, (string Name, bool Derived, bool FillsByNumber, int Line, int Column, string What)>(StringComparer.Ordinal);
        foreach (var argument in all)
        {
            if (firstByName.TryGetValue(argument.Name, out var first))
            {
                var descriptor = first.Derived && argument.Derived ? Diagnostics.SameDerivedName : Diagnostics.SameName;
                this.diagnostics.Add(DiagnosticInfo.At(descriptor, filePath, argument.Line, argument.Column, argument.What, first.What, argument.Name, where));
                continue;
            }

            firstByName[argument.Name] = argument;

            // A derived name is only what the path ends in, so an argument that fills the hole with its number is right; a written name that no text
            // has is a typo or stale.
            if (!holes.Contains(argument.Name) && !argument.FillsByNumber)
            {
                var holeList = holes.Count == 0 ? "no names" : string.Join(", ", holes.Select(x => "{" + x + "}"));
                this.diagnostics.Add(DiagnosticInfo.At(Diagnostics.ArgumentNotInText, filePath, argument.Line, argument.Column, argument.What, argument.Name, where, holeList));
            }
        }

        var countName = count?.DerivedName;
        if (!mayBeNamed)
        {
            // When an argument has no name (SGT3006) and fills no numbered hole, a missing name is most likely that argument's, and SGT3006
            // already says what to do.
            foreach (var text in named)
            {
                foreach (var hole in text.Names)
                {
                    if (!NamedHoles.TryParseIndex(hole, out _) && !firstByName.ContainsKey(hole) && !string.Equals(hole, countName, StringComparison.Ordinal))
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

    /// <summary>
    /// Determines whether ArgumentN fills a hole of a text by its number, which an sgt:Arg named by that number takes from it.
    /// </summary>
    private static bool FillsByNumber(TextUsage text, int index, List<ElementArgument> elementForm)
    {
        return text.Layout is NamedLayout.Named or NamedLayout.Numbered
            && text.Names.Any(x => NamedHoles.TryParseIndex(x, out var number) && number == index && elementForm.All(y => y.Name != x));
    }

    private static bool IsFormattedWithCount(TextUsage text, List<ArgumentUse> attached, List<ElementArgument> elementForm)
    {
        return text.Kind == ExtensionKind.Plural && text.Layout == NamedLayout.Numbered
            && !text.Names.Any(x => NamedHoles.TryParseIndex(x, out var number) && (elementForm.Any(y => y.Name == x) || attached.Any(y => y.Index == number)));
    }

    private static string GetNumberAdvice(TextUsage text, ArgumentUse? count)
    {
        if (text.Kind != ExtensionKind.Plural || count is null || text.Usage.Values!.Count != null)
        {
            return "set sgt:Localizations.ArgumentN with its number, or name it";
        }

        return "the count is {0} only in a plural without arguments and names, so "
            + (count.DerivedName is { } name ? "write {" + name + "} for it" : "write {Count} for it, with <sgt:Arg Placeholder=\"Count\" Value=\"...\"/>")
            + ", and name the other holes";
    }

    /// <summary>
    /// Checks that each numbered hole has an argument of its own (SGT3025). At run time it takes the ArgumentN with its number, whatever name
    /// that has, so a hole shows nothing without one, and the value of another hole when the argument fills that one by name.
    /// </summary>
    private void CheckNumbers(string filePath, XamlElementScan element, IReadOnlyList<TextUsage> texts, List<ArgumentUse> attached, List<ElementArgument> elementForm, ArgumentUse? count)
    {
        // Without any value in XAML, the code or a style may set the arguments. An argument named at run time may fill any hole.
        var hasValue = element.Arguments.Any(x => x.Index == ArgumentUse.ValueIndex && this.IsLocalizations(x.Owner));
        if ((attached.Count == 0 && elementForm.Count == 0 && count is null && !hasValue) || elementForm.Any(x => x.HasUnknownName))
        {
            return;
        }

        foreach (var text in texts.Where(x => x.Layout is NamedLayout.Named or NamedLayout.Numbered))
        {
            // A plural whose numbered holes have no argument is formatted with its count, so {0} is the count.
            var isFormattedWithCount = IsFormattedWithCount(text, attached, elementForm);
            foreach (var hole in text.Names)
            {
                if (!NamedHoles.TryParseIndex(hole, out var number)
                    || elementForm.Any(x => x.Name == hole)
                    || (number == 0 && (hasValue || isFormattedWithCount) && attached.All(x => x.Index != 0)))
                {
                    continue;
                }

                string problem;
                if (attached.FirstOrDefault(x => x.Index == number) is not { } argument)
                {
                    problem = isFormattedWithCount ? "has no argument, so the text is shown as written" : "has no argument, so it shows nothing";
                }
                else if (argument.DerivedName is { } name && text.Names.Contains(name) && elementForm.All(x => x.Name != name))
                {
                    problem = "shows " + argument.Owner.Name + "." + argument.Member + "=\"" + argument.RawValue + "\", which {" + name + "} shows too";
                }
                else
                {
                    continue;
                }

                this.diagnostics.Add(DiagnosticInfo.At(Diagnostics.NumberWithoutArgument, filePath, text.Usage.Line, text.Usage.Column, hole, text.Where, problem, GetNumberAdvice(text, count)));
            }
        }
    }

    private void CheckCount(string filePath, XamlElementScan element, TextUsage text, List<ArgumentUse> attached, List<ElementArgument> elementForm, ArgumentUse? count)
    {
        var countName = text.Usage.Values!.Count;
        if (countName is null)
        {
            var hasValue = element.Arguments.Any(x => x.Index == ArgumentUse.ValueIndex && this.IsLocalizations(x.Owner));
            if (count is null)
            {
                this.diagnostics.Add(DiagnosticInfo.At(Diagnostics.PluralWithoutCount, filePath, text.Usage.Line, text.Usage.Column, text.Where, "has no count; set sgt:Localizations.Count on the element, or Count=<argument name>" + (hasValue ? "; sgt:Localizations.Value is not the count: for a finished plural from C#, " + WrittenText.PluralFromCode : string.Empty)));
            }
            else if (hasValue && text.Names.Contains("0") && IsFormattedWithCount(text, attached, elementForm) && !elementForm.Any(x => x.HasUnknownName))
            {
                // At run time the Value fills {0} before the count does.
                var name = count.DerivedName is { } derived ? ", or write {" + derived + "} for the count" : string.Empty;
                this.diagnostics.Add(DiagnosticInfo.At(Diagnostics.PluralWithoutCount, filePath, text.Usage.Line, text.Usage.Column, text.Where, "shows sgt:Localizations.Value as {0} instead of the count; remove the Value" + name + "; for a finished plural from C#, " + WrittenText.PluralFromCode));
            }

            return;
        }

        if (!text.Names.Contains(countName))
        {
            var names = text.Names.Count == 0 ? "no names" : string.Join(", ", text.Names.Select(x => "{" + x + "}"));
            var advice = long.TryParse(countName, NumberStyles.Integer, CultureInfo.InvariantCulture, out _) ? "; write a number as sgt:Localizations.Count=\"" + countName + "\" on the element" : string.Empty;
            this.diagnostics.Add(DiagnosticInfo.At(Diagnostics.PluralWithoutCount, filePath, text.Usage.Line, text.Usage.Column, text.Where, "has Count='" + countName + "', which names no argument of the text (it has " + names + ")" + advice));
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
