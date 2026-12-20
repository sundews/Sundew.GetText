// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WpfLocalizationGenerator.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Generator;

using System;
using Microsoft.CodeAnalysis;
using Sundew.GetText.Xaml.Generator;

/// <summary>
/// Generates, in every project that references Sundew.GetText.Wpf, a library's own {l:Localize} and {l:Plural} (decision 25) and an
/// application's domain, and checks the texts and arguments of the XAML.
/// </summary>
/// <remarks>
/// Unlike WinUI, WPF keeps the target properties live with bindings and the run time reads the argument names from the binding objects, so
/// nothing at run time depends on this generator but the per-library extensions. WPF compiles a temporary assembly (<c>*_wpftmp</c>) before
/// its second markup pass when XAML uses a type of its own project; the extensions are emitted in both compilations, the diagnostics are
/// reported in the real one only.
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class WpfLocalizationGenerator : IIncrementalGenerator
{
    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        XamlGeneratorPipeline.Initialize(context, XamlPlatform.Wpf, static (text, _) => text.Path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase));
    }
}
