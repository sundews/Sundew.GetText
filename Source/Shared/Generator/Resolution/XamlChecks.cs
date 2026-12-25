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
using Sundew.GetText.Xaml.Generator.Xaml;

/// <summary>
/// Checks one {sgt:Localize} or {sgt:Plural} usage: its markup (SGT3008), its formats (SGT3014, SGT3015), its count (SGT3011), the names of
/// its arguments against the names of its text (SGT3002 to SGT3006), its numbered holes (SGT3025), arguments without a text (SGT3026), its Converter and
/// ConverterParameter (SGT3019 to SGT3022), a target that is translated once (SGT3023) and, on WPF, values the extension cannot take (SGT3201 to SGT3203).
/// </summary>
/// <remarks>
/// On WPF and Avalonia the arguments belong to the extension, so every check is about one usage. An argument's name is the one the run time
/// reads from the binding object: the last segment of its path, or the Placeholder of an sgt:Arg. Every argument also fills the hole with
/// its number, unless an sgt:Arg is named by that number; an argument without a name fills only that one.
/// </remarks>
internal static class XamlChecks
{
    private const string ContentProperty = "Arguments";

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
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.InvalidMarkup, filePath, usage.Line, usage.Column, Describe(usage), usage.Error));
            return;
        }

        CheckConverter(filePath, usage, kind, dialect, diagnostics);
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
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.InvalidMarkup, filePath, usage.Line, usage.Column, Describe(usage), "argument " + group.Key + " is set twice (" + string.Join(" and ", group.Select(x => x.What)) + ")"));
        }

        if (string.IsNullOrEmpty(usage.Text))
        {
            if (kind == ExtensionKind.Plural)
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.InvalidMarkup, filePath, usage.Line, usage.Column, Describe(usage), "a plural needs a text and a plural text"));
            }
            else if (usage.Arguments.Count != 0)
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.ArgumentsWithoutText, filePath, usage.Line, usage.Column, "{" + usage.Extension.Name + "}"));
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

        if (text.Layout is NamedLayout.Named or NamedLayout.Numbered)
        {
            CheckNumbers(filePath, text, diagnostics);
        }
    }

    /// <summary>
    /// Reports a usage whose text is translated once, because its target cannot be bound (SGT3023).
    /// </summary>
    /// <param name="filePath">The XAML file.</param>
    /// <param name="usage">The usage.</param>
    /// <param name="target">The target.</param>
    /// <param name="dialect">The dialect.</param>
    /// <param name="diagnostics">The diagnostics to add to.</param>
    public static void CheckOnceTarget(string filePath, XamlUsage usage, OnceTarget target, XamlDialect dialect, List<DiagnosticInfo> diagnostics)
    {
        if (usage.Error != null || (string.IsNullOrEmpty(usage.Text) && usage.Value is null))
        {
            return;
        }

        var reason = target.IsTriggerValue ? "the value of a trigger or a Condition" : dialect == XamlDialect.Wpf ? "not a dependency property" : "not an Avalonia property";
        diagnostics.Add(DiagnosticInfo.At(Diagnostics.TranslatedOnce, filePath, usage.Line, usage.Column, usage.Extension.Name, target.Name, reason));
    }

    private static string Describe(XamlUsage usage)
    {
        return "{" + usage.Extension.Name + "}" + (usage.Property.Length == 0 ? string.Empty : " on '" + usage.Property + "'");
    }

    private static void CheckConverter(string filePath, XamlUsage usage, ExtensionKind kind, XamlDialect dialect, List<DiagnosticInfo> diagnostics)
    {
        var extension = "{" + usage.Extension.Name + "}";
        if (kind == ExtensionKind.Plural)
        {
            var advice = "Count={Binding ..., Converter=...}";
            if (usage.Converter != null)
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.ConverterOnPlural, filePath, usage.Line, usage.Column, extension, "Converter", advice));
            }

            if (usage.ConverterParameter != null)
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.ConverterOnPlural, filePath, usage.Line, usage.Column, extension, "ConverterParameter", advice));
            }

            return;
        }

        if (usage.Converter is { } converter)
        {
            if (GetUnusedValue(usage) is { } unused)
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.ConverterWithoutValue, filePath, usage.Line, usage.Column, extension, unused.Reason, unused.Advice));
            }

            if (GetNotAnObjectReason(converter, dialect, isConverter: true) is { } reason)
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.ConverterNotAnObject, filePath, usage.Line, usage.Column, "Converter", converter.Raw, extension, reason));
            }
        }
        else if (usage.ConverterParameter != null)
        {
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.ConverterParameterWithoutConverter, filePath, usage.Line, usage.Column, extension));
        }

        if (usage.ConverterParameter is { } parameter && GetNotAnObjectReason(parameter, dialect, isConverter: false) is { } parameterReason)
        {
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.ConverterNotAnObject, filePath, usage.Line, usage.Column, "ConverterParameter", parameter.Raw, extension, parameterReason));
        }
    }

    private static (string Reason, string Advice)? GetUnusedValue(XamlUsage usage)
    {
        if (usage.Value is null)
        {
            // The Source of a binding binds nothing of its own (SGT3016), so only a constant Value reaches the converter there.
            return ("no Value", usage.Context == XamlUsageContext.BindingSource ? "set a constant Value, such as Value=Done, as a binding's Source binds nothing" : "set Value={Binding ...}");
        }

        if (string.IsNullOrEmpty(usage.Text))
        {
            return null;
        }

        // The run time converts the Value only where {0} takes it (LocalizationRequest): a numbered text with a hole, or a named one with {0},
        // when no argument 0 is set. A misplaced text is reported by the format checks.
        var names = new List<string>();
        var layout = NamedHoles.GetArgumentNames(usage.Text!, null, names);
        if (layout is not (NamedLayout.Numbered or NamedLayout.Named))
        {
            return null;
        }

        if (layout == NamedLayout.Numbered ? names.Count == 0 : !names.Any(x => IsNumber(x, 0)))
        {
            return ("its text '" + usage.Text + "' has no {0} that shows the Value", "add {0} to the text, or remove the text to show the Value alone");
        }

        return usage.Arguments.Any(x => x.Index == 0) ? ("argument 0 fills {0} instead of the Value", "remove argument 0, or the Value and the Converter") : null;
    }

    private static string? GetNotAnObjectReason(XamlValue value, XamlDialect dialect, bool isConverter)
    {
        // WPF throws a XamlParseException when it loads a binding or a dynamic resource on a property of a markup extension that is not a
        // BindingBase, such as the Converter and ConverterParameter.
        const string FailsOnWpf = ", which WPF can only set on a dependency property, so the XAML fails when it loads";
        if (IsAnyBinding(value))
        {
            return dialect == XamlDialect.Wpf ? "a binding" + FailsOnWpf : "a binding, which is not bound here";
        }

        if (value.IsDynamicResource && dialect == XamlDialect.Wpf)
        {
            return "a dynamic resource" + FailsOnWpf;
        }

        return isConverter && value.Kind == XamlValueKind.Literal ? "a text, which is not a converter" : null;
    }

    private static bool IsAnyBinding(XamlValue value)
    {
        return value.IsBinding || value.Kind is XamlValueKind.MultiBinding or XamlValueKind.PriorityBinding;
    }

    private static void CheckWpfValues(string filePath, XamlUsage usage, List<DiagnosticInfo> diagnostics)
    {
        const string PositionalAdvice = ", or give it as a positional argument";
        foreach (var argument in usage.Arguments)
        {
            // A positional argument is a parameter of type object, which takes any value.
            if (argument.Source != XamlArgumentSource.Positional)
            {
                var property = argument.Source == XamlArgumentSource.Property ? "Argument" + argument.Index.ToString(CultureInfo.InvariantCulture) : ContentProperty;
                CheckWpfValue(filePath, usage, property, argument.Value, argument.Line, argument.Column, PositionalAdvice, diagnostics);
            }
        }

        if (usage.Value is { } value)
        {
            CheckWpfValue(filePath, usage, "Value", value, usage.Line, usage.Column, string.Empty, diagnostics);
        }

        if (usage.Count is { } count)
        {
            CheckWpfValue(filePath, usage, "Count", count, usage.Line, usage.Column, PositionalAdvice + " and set Count=" + (count.Name ?? "<argument name>"), diagnostics);
        }
    }

    private static void CheckWpfValue(string filePath, XamlUsage usage, string property, XamlValue value, int line, int column, string templateBindingAdvice, List<DiagnosticInfo> diagnostics)
    {
        var extension = "{" + usage.Extension.Name + "}";
        if (value.Kind == XamlValueKind.Static)
        {
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.StaticOnBindingProperty, filePath, line, column, property, value.Raw, extension));
        }
        else if (value.Kind == XamlValueKind.TemplateBinding)
        {
            var path = XamlValueReader.GetTemplatedParentPath(value);
            var isContent = property == ContentProperty;
            var written = isContent ? "the content argument " + value.Raw : property + "=" + value.Raw;
            var binding = isContent
                ? "<Binding Path=\"" + path + "\" RelativeSource=\"{RelativeSource TemplatedParent}\"/>"
                : property + "={Binding " + path + ", RelativeSource={RelativeSource TemplatedParent}}";
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.TemplateBindingOnBindingProperty, filePath, line, column, written, extension, binding, templateBindingAdvice));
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
        // A binding's Source is one live translation, formatted with the usage's constants; nothing binds its own bindings.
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
            diagnostics.Add(DiagnosticInfo.At(Diagnostics.PluralWithoutCount, filePath, text.Usage.Line, text.Usage.Column, text.Where, "has no count; set Count={Binding ...}, Count=<argument name> or a number such as Count=2"));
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
        var holes = text.Names.Where(x => !NamedHoles.TryParseIndex(x, out _)).ToList();
        var holeList = string.Join(", ", text.Names.Select(x => "{" + x + "}"));
        var mayBeNamed = text.Usage.Count is { HasUnknownName: true };
        var seen = new Dictionary<string, XamlArgument>(StringComparer.Ordinal);
        foreach (var argument in text.Usage.Arguments.OrderBy(x => x.Index))
        {
            var value = argument.Value;
            if (value.Name is null)
            {
                var number = argument.Index.ToString(CultureInfo.InvariantCulture);
                mayBeNamed |= value.HasUnknownName || !FillsByNumber(text, argument);
                if (dialect == XamlDialect.Wpf && value.Kind is XamlValueKind.MultiBinding or XamlValueKind.PriorityBinding)
                {
                    diagnostics.Add(DiagnosticInfo.At(Diagnostics.MultiBindingWithoutName, filePath, argument.Line, argument.Column, argument.What, text.Where, value.Kind.ToString(), number));
                }
                else
                {
                    diagnostics.Add(DiagnosticInfo.At(Diagnostics.ArgumentWithoutName, filePath, argument.Line, argument.Column, argument.What, text.Where, value.NameError ?? "no name", DescribeWithoutName(value, number)));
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

            // A binding's name is only what its path ends in, so one that fills the hole with its number is right; a written name that the text
            // does not have is a typo or stale.
            if (!text.Names.Contains(value.Name) && (value.IsExplicitName || !FillsByNumber(text, argument)))
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.ArgumentNotInText, filePath, argument.Line, argument.Column, argument.What, value.Name, text.Where, holeList));
            }
        }

        if (mayBeNamed)
        {
            // An argument without a name (SGT3006) that fills no numbered hole is most likely the one a named hole misses, and SGT3006 already
            // says what to do. A Placeholder that is not a text may be any name.
            return;
        }

        var countName = GetCountName(text);
        foreach (var hole in holes)
        {
            if (!seen.ContainsKey(hole) && !string.Equals(hole, countName, StringComparison.Ordinal))
            {
                diagnostics.Add(DiagnosticInfo.At(Diagnostics.NameWithoutArgument, filePath, text.Usage.Line, text.Usage.Column, hole, text.Where));
            }
        }
    }

    /// <summary>
    /// Checks that each numbered hole has an argument of its own (SGT3025). At run time it takes the argument with its number, whatever that
    /// argument is called, so a hole shows nothing without one, and the value of another hole when the argument fills that one by name.
    /// </summary>
    private static void CheckNumbers(string filePath, TextUsage text, List<DiagnosticInfo> diagnostics)
    {
        var usage = text.Usage;
        var arguments = usage.Arguments;
        if (arguments.Any(x => x.Value.HasUnknownName) || arguments.GroupBy(x => x.Index).Any(x => x.Count() > 1))
        {
            // An argument named at run time may fill any hole, and an argument set twice is an error of its own (SGT3008).
            return;
        }

        // A plural without arguments is formatted with its count, so {0} is the count, but only when the text has numbered holes only.
        var isFormattedWithCount = text.Kind == ExtensionKind.Plural && arguments.Count == 0 && text.Layout == NamedLayout.Numbered;
        foreach (var hole in text.Names)
        {
            if (!NamedHoles.TryParseIndex(hole, out var number)
                || arguments.Any(x => x.Value.Name == hole)
                || (number == 0 && (usage.Value != null || isFormattedWithCount) && arguments.All(x => x.Index != 0)))
            {
                continue;
            }

            string problem;
            if (arguments.FirstOrDefault(x => x.Index == number) is not { } argument)
            {
                problem = isFormattedWithCount ? "has no argument, so the text is shown as written" : "has no argument, so it shows nothing";
            }
            else if (argument.Value.Name is { } name && text.Names.Contains(name))
            {
                problem = "shows " + argument.What + ", which {" + name + "} shows too";
            }
            else
            {
                continue;
            }

            diagnostics.Add(DiagnosticInfo.At(Diagnostics.NumberWithoutArgument, filePath, usage.Line, usage.Column, hole, text.Where, problem, GetNumberAdvice(text)));
        }
    }

    private static string GetNumberAdvice(TextUsage text)
    {
        if (text.Kind != ExtensionKind.Plural || text.Usage.Count is not { } count || IsArgumentName(count))
        {
            return "add an argument with its number, or name it";
        }

        return "the count is {0} only in a plural without arguments and names, so "
            + (GetCountName(text) is { } name ? "write {" + name + "} for it" : "write {Count} for it, with Count={sgt:Arg Count, ...}")
            + ", and name the other holes";
    }

    private static bool IsArgumentName(XamlValue count)
    {
        return count.Kind == XamlValueKind.Literal && BindingPathName.IsIdentifier(count.Raw.Trim());
    }

    private static string? GetCountName(TextUsage text)
    {
        return text.Usage.Count is { } count && (count.IsBinding || count.Kind == XamlValueKind.Arg) ? count.Name : null;
    }

    private static string DescribeWithoutName(XamlValue value, string number)
    {
        return value.HasUnknownName
            ? "the build cannot check which hole it fills; write the name as a text, as in {sgt:Arg Placeholder, ...}"
            : "it fills only the hole {" + number + "}, and a named hole without its argument stays visible, so name it with {sgt:Arg Placeholder, ...}";
    }

    /// <summary>
    /// Determines whether an argument fills the hole with its number, which an sgt:Arg named by that number takes from it.
    /// </summary>
    private static bool FillsByNumber(TextUsage text, XamlArgument argument)
    {
        return text.Names.Any(x => IsNumber(x, argument.Index) && text.Usage.Arguments.All(y => y.Value.Name != x));
    }

    private static bool IsNumber(string name, int number)
    {
        return NamedHoles.TryParseIndex(name, out var index) && index == number;
    }
}
