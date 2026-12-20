// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlChecks.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Resolution;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Sundew.GetText.Internal;
using Sundew.GetText.Xaml.Generator.Model;

/// <summary>
/// Checks one {sgt:Localize} or {sgt:Plural} usage: its markup (SGT3008), its formats (SGT3014, SGT3015), its count (SGT3011), the names of
/// its arguments against the names of its text (SGT3002 to SGT3006) and, on WPF, values the extension cannot take (SGT3201, SGT3202).
/// </summary>
/// <remarks>
/// On WPF and Avalonia the arguments belong to the extension, so every check is about one usage. An argument's name is the one the run time
/// reads from the binding object: the last segment of its path, or the Name of an sgt:Arg; an argument without one fills the hole at its own
/// position.
/// </remarks>
internal static class XamlChecks
{
    private static readonly char[] Braces = { '{', '}' };

    /// <summary>
    /// Checks a usage.
    /// </summary>
    /// <param name="filePath">The XAML file.</param>
    /// <param name="usage">The usage.</param>
    /// <param name="kind">The extension kind.</param>
    /// <param name="dialect">The dialect.</param>
    /// <param name="isAot">Whether the project is compiled with NativeAOT or claims to be compatible with it.</param>
    /// <param name="diagnostics">The diagnostics to add to.</param>
    public static void Check(string filePath, XamlUsage usage, ExtensionKind kind, XamlDialect dialect, bool isAot, List<DiagnosticInfo> diagnostics)
    {
        if (usage.Error != null)
        {
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.InvalidMarkup, filePath, usage.Line, usage.Column, usage.Extension.Name, usage.Property, usage.Error));
            return;
        }

        if (dialect == XamlDialect.Wpf)
        {
            CheckWpfValues(filePath, usage, diagnostics);
        }
        else
        {
            CheckAvaloniaValues(filePath, usage, isAot, diagnostics);
        }

        if (usage.Context == XamlUsageContext.BindingSource)
        {
            CheckSource(filePath, usage, dialect, diagnostics);
        }

        foreach (var group in usage.Arguments.GroupBy(x => x.Index).Where(x => x.Count() > 1))
        {
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.InvalidMarkup, filePath, usage.Line, usage.Column, usage.Extension.Name, usage.Property, "argument " + group.Key + " is set twice (" + string.Join(" and ", group.Select(x => x.What)) + ")"));
        }

        if (string.IsNullOrEmpty(usage.Text))
        {
            if (kind == ExtensionKind.Plural)
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.InvalidMarkup, filePath, usage.Line, usage.Column, usage.Extension.Name, usage.Property, "a plural needs a text and a plural text"));
            }

            return;
        }

        var text = TextUsage.Create(usage, kind);
        FormatChecks.Check(filePath, text, diagnostics);
        if (kind == ExtensionKind.Plural)
        {
            CheckCount(filePath, text, diagnostics);
            CheckNullText(filePath, text, diagnostics);
        }

        if (text.Layout == NamedLayout.Named)
        {
            CheckNames(filePath, text, dialect, diagnostics);
        }
    }

    private static void CheckWpfValues(string filePath, XamlUsage usage, List<DiagnosticInfo> diagnostics)
    {
        var extension = "{" + usage.Extension.Name + "}";
        foreach (var argument in usage.Arguments)
        {
            if (argument.Source != XamlArgumentSource.Positional && argument.Value.Kind == XamlValueKind.Static)
            {
                var property = argument.Source == XamlArgumentSource.Property ? "Argument" + argument.Index.ToString(CultureInfo.InvariantCulture) : "Arguments";
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.StaticOnBindingProperty, filePath, argument.Line, argument.Column, property, argument.Value.Raw, extension));
            }
        }

        if (usage.Value?.Kind == XamlValueKind.Static)
        {
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.StaticOnBindingProperty, filePath, usage.Line, usage.Column, "Value", usage.Value.Raw, extension));
        }

        if (usage.Count?.Kind == XamlValueKind.Static)
        {
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.StaticOnBindingProperty, filePath, usage.Line, usage.Column, "Count", usage.Count.Raw, extension));
        }
    }

    private static void CheckAvaloniaValues(string filePath, XamlUsage usage, bool isAot, List<DiagnosticInfo> diagnostics)
    {
        var extension = "{" + usage.Extension.Name + "}";
        if (usage.IsSourceWithPathWithoutDataType)
        {
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.PathOnLocalizedSource, filePath, usage.Line, usage.Column, usage.Extension.Name));
        }

        if (!isAot)
        {
            return;
        }

        foreach (var argument in usage.Arguments)
        {
            if (argument.Value.Kind == XamlValueKind.ReflectionBinding)
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.ReflectionBindingUnderAot, filePath, argument.Line, argument.Column, argument.What, argument.Value.Raw, extension));
            }
        }

        if (usage.Value?.Kind == XamlValueKind.ReflectionBinding)
        {
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.ReflectionBindingUnderAot, filePath, usage.Line, usage.Column, "Value", usage.Value.Raw, extension));
        }

        if (usage.Count?.Kind == XamlValueKind.ReflectionBinding)
        {
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.ReflectionBindingUnderAot, filePath, usage.Line, usage.Column, "Count", usage.Count.Raw, extension));
        }
    }

    private static void CheckSource(string filePath, XamlUsage usage, XamlDialect dialect, List<DiagnosticInfo> diagnostics)
    {
        // Decision 20: a binding's Source is one live translation, formatted with the usage's constants; nothing binds its own bindings.
        var name = usage.Extension.Name;
        foreach (var argument in usage.Arguments)
        {
            if (argument.Value.IsBound)
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.BoundValueOnLocalizedSource, filePath, argument.Line, argument.Column, argument.What, name));
            }
        }

        if (usage.Value is { IsBound: true } value)
        {
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.BoundValueOnLocalizedSource, filePath, usage.Line, usage.Column, "Value=" + value.Raw, name));
        }

        if (usage.Count is { IsBound: true } count)
        {
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.BoundValueOnLocalizedSource, filePath, usage.Line, usage.Column, "Count=" + count.Raw, name));
        }

        if (usage.WritingSourceMode != null)
        {
            var consequence = dialect == XamlDialect.Wpf
                ? "WPF fails to load the XAML"
                : "an edit stays only until the language changes";
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.WritingBindingOnLocalizedSource, filePath, usage.Line, usage.Column, name, usage.WritingSourceMode, consequence));
        }
    }

    private static void CheckCount(string filePath, TextUsage text, List<DiagnosticInfo> diagnostics)
    {
        var count = text.Usage.Count;
        if (count is null)
        {
            if (text.Usage.Arguments.Count != 1)
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.PluralWithoutCount, filePath, text.Usage.Line, text.Usage.Column, text.Where, "has no count; set Count={Binding ...} or Count=<argument name>, or give it exactly one argument, which then is the count"));
            }

            return;
        }

        if (count.Kind != XamlValueKind.Literal)
        {
            return;
        }

        var raw = count.Raw.Trim();
        if (long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
        {
            return;
        }

        if (!BindingPathName.IsIdentifier(raw))
        {
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.PluralWithoutCount, filePath, text.Usage.Line, text.Usage.Column, text.Where, "has Count='" + raw + "', which is neither an argument name nor a whole number"));
            return;
        }

        if (!text.Names.Contains(raw))
        {
            var names = text.Names.Count == 0 ? "no names" : string.Join(", ", text.Names.Select(x => "{" + x + "}"));
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.PluralWithoutCount, filePath, text.Usage.Line, text.Usage.Column, text.Where, "has Count='" + raw + "', which names no argument of the text (it has " + names + ")"));
        }
    }

    private static void CheckNullText(string filePath, TextUsage text, List<DiagnosticInfo> diagnostics)
    {
        var nullText = text.Usage.NullText;
        if (nullText != null && nullText.IndexOfAny(Braces) >= 0)
        {
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.BracesInNullText, filePath, text.Usage.Line, text.Usage.Column, nullText, text.Where));
        }
    }

    private static void CheckNames(string filePath, TextUsage text, XamlDialect dialect, List<DiagnosticInfo> diagnostics)
    {
        var holes = text.Names.Where(x => !IsNumber(x)).Distinct(StringComparer.Ordinal).ToList();
        var holeList = holes.Count == 0 ? "no names" : string.Join(", ", holes.Select(x => "{" + x + "}"));
        var unnamed = 0;
        var seen = new Dictionary<string, XamlArgument>(StringComparer.Ordinal);
        foreach (var argument in text.Usage.Arguments.OrderBy(x => x.Index))
        {
            var value = argument.Value;
            if (value.Name is null)
            {
                unnamed++;
                if (dialect == XamlDialect.Wpf && value.Kind is XamlValueKind.MultiBinding or XamlValueKind.PriorityBinding)
                {
                    diagnostics.Add(DiagnosticInfo.At(Diagnostics.MultiBindingWithoutName, filePath, argument.Line, argument.Column, argument.What, text.Where, value.Kind.ToString()));
                }
                else
                {
                    diagnostics.Add(DiagnosticInfo.At(Diagnostics.ArgumentWithoutName, filePath, argument.Line, argument.Column, argument.What, text.Where, value.NameError ?? "no name"));
                }

                continue;
            }

            if (seen.TryGetValue(value.Name, out var first))
            {
                var descriptor = !first.Value.IsExplicitName && !value.IsExplicitName ? Diagnostics.SameDerivedName : Diagnostics.SameName;
                diagnostics.Add(DiagnosticInfo.At(descriptor, filePath, argument.Line, argument.Column, argument.What, first.What, value.Name, text.Where));
                continue;
            }

            seen[value.Name] = argument;
            if (!holes.Contains(value.Name))
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.ArgumentNotInText, filePath, argument.Line, argument.Column, argument.What, value.Name, text.Where, holeList));
            }
        }

        if (unnamed != 0)
        {
            // An argument without a name fills the hole at its position, and SGT3006 already says how to name it.
            return;
        }

        var countName = text.Usage.Count is { IsBinding: true } count ? count.Name : null;
        foreach (var hole in holes)
        {
            if (!seen.ContainsKey(hole) && !string.Equals(hole, countName, StringComparison.Ordinal))
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.NameWithoutArgument, filePath, text.Usage.Line, text.Usage.Column, hole, text.Where));
            }
        }
    }

    private static bool IsNumber(string name)
    {
        return name.Length != 0 && name.All(x => x >= '0' && x <= '9');
    }
}
