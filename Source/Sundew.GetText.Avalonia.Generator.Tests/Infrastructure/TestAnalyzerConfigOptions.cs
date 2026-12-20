// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestAnalyzerConfigOptions.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Generator.Tests.Infrastructure;

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Analyzer config options from a dictionary.
/// </summary>
public sealed class TestAnalyzerConfigOptions : AnalyzerConfigOptions
{
    private readonly IReadOnlyDictionary<string, string> values;

    public TestAnalyzerConfigOptions(IReadOnlyDictionary<string, string> values)
    {
        this.values = values;
    }

    public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value)
    {
        return this.values.TryGetValue(key, out value);
    }
}
