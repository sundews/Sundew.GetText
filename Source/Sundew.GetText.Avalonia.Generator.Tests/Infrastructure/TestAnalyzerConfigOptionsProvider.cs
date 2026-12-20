// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestAnalyzerConfigOptionsProvider.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Generator.Tests.Infrastructure;

using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

/// <summary>
/// Analyzer config options as MSBuild writes them: global build_property.Name values and per additional file build_metadata.AdditionalFiles.Name values.
/// </summary>
public sealed class TestAnalyzerConfigOptionsProvider : AnalyzerConfigOptionsProvider
{
    private static readonly AnalyzerConfigOptions Empty = new TestAnalyzerConfigOptions(new Dictionary<string, string>());
    private readonly IReadOnlyDictionary<string, AnalyzerConfigOptions> fileOptions;

    public TestAnalyzerConfigOptionsProvider(IReadOnlyDictionary<string, string> globalOptions, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> fileOptions)
    {
        this.GlobalOptions = new TestAnalyzerConfigOptions(globalOptions);
        var options = new Dictionary<string, AnalyzerConfigOptions>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in fileOptions)
        {
            options[pair.Key] = new TestAnalyzerConfigOptions(pair.Value);
        }

        this.fileOptions = options;
    }

    public override AnalyzerConfigOptions GlobalOptions { get; }

    public override AnalyzerConfigOptions GetOptions(SyntaxTree tree)
    {
        return Empty;
    }

    public override AnalyzerConfigOptions GetOptions(AdditionalText textFile)
    {
        return this.fileOptions.TryGetValue(textFile.Path, out var options) ? options : Empty;
    }
}
