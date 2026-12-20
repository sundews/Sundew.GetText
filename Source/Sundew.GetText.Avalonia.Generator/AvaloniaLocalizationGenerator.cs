// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AvaloniaLocalizationGenerator.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Generator;

using System;
using Microsoft.CodeAnalysis;
using Sundew.GetText.Xaml.Generator;

/// <summary>
/// Generates, in every project that references Sundew.GetText.Avalonia, a library's own {l:Localize} and {l:Plural} (decision 25) and an
/// application's domain, and checks the texts and arguments of the XAML.
/// </summary>
/// <remarks>
/// Avalonia keeps the target properties live with bindings and the run time reads the argument names from the binding objects, so nothing at
/// run time depends on this generator but the per-library extensions. Avalonia gives the generator its XAML itself: the AdditionalFiles whose
/// SourceItemGroup is AvaloniaXaml (.axaml, and .xaml of Avalonia projects).
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class AvaloniaLocalizationGenerator : IIncrementalGenerator
{
    /// <summary>The item group Avalonia puts its XAML files in.</summary>
    public const string AvaloniaXamlItemGroup = "AvaloniaXaml";

    private const string SourceItemGroupKey = "build_metadata.AdditionalFiles.SourceItemGroup";

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        XamlGeneratorPipeline.Initialize(
            context,
            XamlPlatform.Avalonia,
            static (_, options) => options.TryGetValue(SourceItemGroupKey, out var group) && string.Equals(group?.Trim(), AvaloniaXamlItemGroup, StringComparison.Ordinal));
    }
}
