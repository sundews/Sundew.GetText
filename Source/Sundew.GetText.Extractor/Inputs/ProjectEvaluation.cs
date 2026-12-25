// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ProjectEvaluation.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Inputs;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

/// <summary>
/// The properties and items MSBuild evaluated for a project: one evaluation, or one per target framework of a project with
/// <c>TargetFrameworks</c>. A property is taken from the first target framework; a switch is on when it is on for any; the items are those
/// of every target framework, each once.
/// </summary>
internal sealed class ProjectEvaluation
{
    private readonly IReadOnlyList<IReadOnlyDictionary<string, string>> properties;
    private readonly IReadOnlyList<IReadOnlyDictionary<string, IReadOnlyList<EvaluatedItem>>> items;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProjectEvaluation"/> class.
    /// </summary>
    /// <param name="properties">The properties of each evaluation, by name.</param>
    /// <param name="items">The items of each evaluation, by item type.</param>
    /// <param name="targetFrameworks">The target frameworks evaluated one by one; empty when the project was evaluated once.</param>
    public ProjectEvaluation(IReadOnlyList<IReadOnlyDictionary<string, string>> properties, IReadOnlyList<IReadOnlyDictionary<string, IReadOnlyList<EvaluatedItem>>> items, IReadOnlyList<string> targetFrameworks)
    {
        this.properties = properties;
        this.items = items;
        this.TargetFrameworks = targetFrameworks;
    }

    /// <summary>
    /// Gets the target frameworks evaluated one by one; empty when the project was evaluated once.
    /// </summary>
    public IReadOnlyList<string> TargetFrameworks { get; }

    /// <summary>
    /// Reads the JSON that <c>dotnet msbuild -getProperty -getItem</c> writes: <c>{ "Properties": { ... }, "Items": { ... } }</c>.
    /// </summary>
    /// <param name="output">The standard output; text before the JSON, such as a banner, is skipped.</param>
    /// <returns>The evaluation, or <see langword="null"/> when the output holds no such JSON.</returns>
    public static ProjectEvaluation? Parse(string output)
    {
        // The JSON starts on a line of its own.
        var start = output.StartsWith('{') ? 0 : output.IndexOf("\n{", StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(output.AsMemory(start));
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (root.TryGetProperty("Properties", out var propertiesElement) && propertiesElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in propertiesElement.EnumerateObject())
                {
                    properties[property.Name] = property.Value.ValueKind == JsonValueKind.String ? property.Value.GetString() ?? string.Empty : property.Value.ToString();
                }
            }

            var items = new Dictionary<string, IReadOnlyList<EvaluatedItem>>(StringComparer.OrdinalIgnoreCase);
            if (root.TryGetProperty("Items", out var itemsElement) && itemsElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var itemType in itemsElement.EnumerateObject())
                {
                    var list = new List<EvaluatedItem>();
                    if (itemType.Value.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in itemType.Value.EnumerateArray())
                        {
                            var metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                            foreach (var value in item.EnumerateObject())
                            {
                                metadata[value.Name] = value.Value.ValueKind == JsonValueKind.String ? value.Value.GetString() ?? string.Empty : value.Value.ToString();
                            }

                            list.Add(new EvaluatedItem(metadata.TryGetValue("Identity", out var identity) ? identity : string.Empty, metadata));
                        }
                    }

                    items[itemType.Name] = list;
                }
            }

            return new ProjectEvaluation(new[] { properties }, new[] { items }, Array.Empty<string>());
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Joins the evaluations of a project's target frameworks.
    /// </summary>
    /// <param name="evaluations">The evaluations, one per target framework, in the order of <c>TargetFrameworks</c>.</param>
    /// <param name="targetFrameworks">The target frameworks.</param>
    /// <returns>The joined evaluation.</returns>
    public static ProjectEvaluation Join(IReadOnlyList<ProjectEvaluation> evaluations, IReadOnlyList<string> targetFrameworks)
    {
        return new ProjectEvaluation(evaluations.SelectMany(x => x.properties).ToList(), evaluations.SelectMany(x => x.items).ToList(), targetFrameworks);
    }

    /// <summary>
    /// Gets a property of the first target framework.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The trimmed value, or <see langword="null"/> when it is empty.</returns>
    public string? GetProperty(string name)
    {
        return this.properties.Count != 0 && this.properties[0].TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;
    }

    /// <summary>
    /// Determines whether a property is <c>true</c> for any target framework.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public bool IsTrue(string name)
    {
        return this.properties.Any(x => x.TryGetValue(name, out var value) && string.Equals(value.Trim(), "true", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Gets the items of a type: those of the first target framework, then those only the others have, each once by identity, defining file
    /// <c>As</c> and <c>Generate</c>, which tell aliases with the same <c>Include</c> apart.
    /// </summary>
    /// <param name="itemType">The item type.</param>
    /// <returns>The items.</returns>
    public IReadOnlyList<EvaluatedItem> GetItems(string itemType)
    {
        var result = new List<EvaluatedItem>();
        var seen = new HashSet<(string Identity, string? DefiningFile, string? As, string? Generate)>();
        for (var index = 0; index < this.items.Count; index++)
        {
            if (!this.items[index].TryGetValue(itemType, out var list))
            {
                continue;
            }

            foreach (var item in list)
            {
                var key = (item.Identity, item.GetMetadata("DefiningProjectFullPath"), item.GetMetadata("As"), item.GetMetadata("Generate"));
                if (index == 0)
                {
                    seen.Add(key);
                    result.Add(item);
                }
                else if (seen.Add(key))
                {
                    result.Add(item);
                }
            }
        }

        return result;
    }
}
