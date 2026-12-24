// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlArgumentPlanBuilder.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.Diagnostics;

/// <summary>
/// Collects the values of one usage into a <see cref="XamlArgumentPlan{TBinding}"/>: the rules shared by WPF and Avalonia. A platform reads
/// its own kinds of values (<see cref="Read"/>, <see cref="ReadCount"/>).
/// </summary>
/// <remarks>
/// As on WinUI, an argument without a name (a constant, a binding without a path, an indexer) has only its number: it fills a hole such as
/// <c>{0}</c>, and never a named one, which stays visible as written (SGT3006).
/// </remarks>
/// <typeparam name="TBinding">The platform's binding type.</typeparam>
internal abstract class XamlArgumentPlanBuilder<TBinding>
    where TBinding : class
{
    private readonly List<TBinding> children = new List<TBinding>();
    private readonly Dictionary<int, (XamlValueSource Source, string? Name, string What)> arguments = new Dictionary<int, (XamlValueSource Source, string? Name, string What)>();

    /// <summary>
    /// Initializes a new instance of the <see cref="XamlArgumentPlanBuilder{TBinding}"/> class.
    /// </summary>
    /// <param name="usage">The usage.</param>
    protected XamlArgumentPlanBuilder(ExtensionUsage usage)
    {
        this.Usage = usage;
    }

    /// <summary>
    /// Gets the usage.
    /// </summary>
    protected ExtensionUsage Usage { get; }

    /// <summary>
    /// Collects the positional, ArgumentN and content arguments, Value and Count, and builds the plan.
    /// </summary>
    /// <param name="plan">The plan.</param>
    /// <returns><see langword="false"/> when two arguments have the same index (SGT3008), so the text is shown untranslated.</returns>
    public bool TryBuild(out XamlArgumentPlan<TBinding> plan)
    {
        var usage = this.Usage;
        for (var index = 0; index < usage.Positional.Count; index++)
        {
            if (!this.TryAdd(index, usage.Positional[index], "positional argument " + index))
            {
                plan = null!;
                return false;
            }
        }

        for (var index = 0; index < usage.Properties.Count; index++)
        {
            if (usage.Properties[index] is { } property && !this.TryAdd(index, property, "Argument" + index))
            {
                plan = null!;
                return false;
            }
        }

        var first = usage.Positional.Count;
        for (var index = 0; index < usage.Content.Count; index++)
        {
            if (!this.TryAdd(first + index, usage.Content[index], "content argument " + index))
            {
                plan = null!;
                return false;
            }
        }

        plan = this.Build();
        return true;
    }

    /// <summary>
    /// Reads a value: a constant, or a binding added by <see cref="AddChild"/>.
    /// </summary>
    /// <param name="value">The value as XAML gave it.</param>
    /// <param name="name">The argument name it gives (a binding path's last name, or sgt:Arg's Placeholder), or <see langword="null"/>.</param>
    /// <returns>The source of the value.</returns>
    protected abstract XamlValueSource Read(object? value, out string? name);

    /// <summary>
    /// Reads the Count of a plural.
    /// </summary>
    /// <param name="count">The Count as XAML gave it.</param>
    /// <param name="countName">The name of the argument it counts by (<c>Count=Total</c>), or <see langword="null"/>.</param>
    /// <param name="boundCountName">The name a bound Count gives, or <see langword="null"/>.</param>
    /// <returns>The source of the count, or <see langword="null"/> when it is an argument name or not a count.</returns>
    protected abstract XamlValueSource? ReadCount(object count, out string? countName, out string? boundCountName);

    /// <summary>
    /// Adds a bound value as a child of the MultiBinding.
    /// </summary>
    /// <param name="binding">The binding.</param>
    /// <returns>The source of the value.</returns>
    protected XamlValueSource AddChild(TBinding binding)
    {
        this.children.Add(binding);

        // Child 0 is the language signal.
        return XamlValueSource.Child(this.children.Count);
    }

    private bool TryAdd(int index, object? value, string what)
    {
        if (this.arguments.TryGetValue(index, out var existing))
        {
            Trace.TraceWarning($"Sundew.GetText: {this.Usage} sets argument {index} twice ({existing.What} and {what}), so it shows its text untranslated (SGT3008).");
            return false;
        }

        var source = this.Read(value, out var name);
        this.arguments[index] = (source, name, what);
        return true;
    }

    private XamlArgumentPlan<TBinding> Build()
    {
        var length = 0;
        foreach (var index in this.arguments.Keys)
        {
            length = Math.Max(length, index + 1);
        }

        var sources = new XamlValueSource[length];
        var names = new string?[length];
        for (var index = 0; index < length; index++)
        {
            if (this.arguments.TryGetValue(index, out var argument))
            {
                sources[index] = argument.Source;
                names[index] = argument.Name;
            }
            else
            {
                sources[index] = XamlValueSource.Constant(null);
            }
        }

        var usage = this.Usage;
        var value = usage.Value is null ? null : this.Read(usage.Value, out _);
        XamlValueSource? count = null;
        string? countName = null;
        string? boundCountName = null;
        if (usage.IsPlural)
        {
            if (usage.Count != null)
            {
                count = this.ReadCount(usage.Count, out countName, out boundCountName);
            }
            else if (this.arguments.Count == 1)
            {
                // A plural without a Count is counted by its only argument, as in '{Count} file' with {Binding Count}, also when it has no name.
                foreach (var argument in this.arguments.Values)
                {
                    count = argument.Source;
                }
            }
        }

        return new XamlArgumentPlan<TBinding>(this.children, new XamlArgumentLayout(sources, value, count), new ArgumentNameEntry(names, boundCountName), countName, length != 0, value != null);
    }
}
