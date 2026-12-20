// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RepeatedListOptions.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.CommandLine;

using System;
using System.Collections.Generic;

/// <summary>
/// Works around Sundew.CommandLine 10.0.20, where a list option given twice keeps only the values of the last one
/// (<c>AddOptionalList</c> clears the list each time): <c>--po a.po --po b.po</c> is passed on as <c>--po a.po b.po</c>, so every value
/// counts. A list option takes the values up to the next option; <c>--alias</c> takes its first value and then only values of the form
/// <c>Name=Kind</c>, so in <c>sgx extract --alias Tr=L App.csproj</c> the project stays an input (it is moved before the options).
/// </summary>
internal static class RepeatedListOptions
{
    private static readonly Dictionary<string, string[]> ListOptions = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["extract"] = new[] { "project", "alias" },
        ["x"] = new[] { "project", "alias" },
        ["update"] = new[] { "po", "project" },
        ["u"] = new[] { "po", "project" },
        ["export"] = new[] { "po", "language", "project" },
        ["e"] = new[] { "po", "language", "project" },
        ["stats"] = new[] { "po", "project" },
        ["s"] = new[] { "po", "project" },
        ["compile"] = new[] { "po", "project" },
        ["c"] = new[] { "po", "project" },
    };

    /// <summary>
    /// Merges the repeated list options of a command line into the first of each.
    /// </summary>
    /// <param name="args">The arguments: the verb first.</param>
    /// <returns>The arguments with each list option once, where it first occurred, holding every value given to it.</returns>
    public static IReadOnlyList<string> Merge(IReadOnlyList<string> args)
    {
        if (args.Count == 0 || !ListOptions.TryGetValue(args[0], out var names))
        {
            return args;
        }

        // First every value of each list option, then the arguments with each list option once, where it first occurred.
        var values = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        for (var index = 1; index < args.Count; index++)
        {
            var name = GetListName(args[index], names);
            if (name is null)
            {
                continue;
            }

            if (!values.TryGetValue(name, out var list))
            {
                list = new List<string>();
                values.Add(name, list);
            }

            for (var taken = 0; IsValueOf(name, args, index + 1, taken); taken++)
            {
                list.Add(args[++index]);
            }
        }

        // The inputs that follow the values of --alias go first, right after the verb, where nothing can take them as option values.
        var inputs = new List<string>();
        var rest = new List<string>(args.Count);
        var written = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 1; index < args.Count; index++)
        {
            var name = GetListName(args[index], names);
            if (name is null)
            {
                rest.Add(args[index]);
                continue;
            }

            if (written.Add(name))
            {
                rest.Add(args[index]);
                rest.AddRange(values[name]);
            }

            for (var taken = 0; IsValueOf(name, args, index + 1, taken); taken++)
            {
                index++;
            }

            while (name == "alias" && index + 1 < args.Count && !IsOption(args[index + 1]))
            {
                inputs.Add(args[++index]);
            }
        }

        var merged = new List<string>(args.Count) { args[0] };
        merged.AddRange(inputs);
        merged.AddRange(rest);
        return merged;
    }

    private static string? GetListName(string argument, string[] names)
    {
        var name = argument.StartsWith("--", StringComparison.Ordinal) ? argument.Substring(2) : null;
        return name != null && Array.IndexOf(names, name) >= 0 ? name : null;
    }

    private static bool IsValueOf(string name, IReadOnlyList<string> args, int index, int taken)
    {
        // --alias always takes its first value, so a value without '=' is reported as a wrong alias rather than missing.
        return index < args.Count && !IsOption(args[index]) && (name != "alias" || taken == 0 || args[index].Contains('=', StringComparison.Ordinal));
    }

    private static bool IsOption(string argument)
    {
        return argument.Length > 1 && argument[0] == '-';
    }
}
