// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WinUIGenerationResult.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Model;

using Sundew.GetText.Generator.Model;

/// <summary>
/// The resolved output of the WinUI generator.
/// </summary>
/// <param name="Facts">The project facts.</param>
/// <param name="Properties">The property table entries.</param>
/// <param name="Roots">The XAML files with argument names.</param>
/// <param name="Diagnostics">The diagnostics.</param>
/// <param name="Files">The number of XAML files.</param>
/// <param name="Usages">The number of {sgt:Localize} and {sgt:Plural} usages.</param>
/// <param name="EmitExtensions">Whether the library's own Localize and Plural are emitted (decision 25).</param>
/// <param name="EmitApplicationDomain">Whether the application's domain is set by a module initializer.</param>
internal sealed record WinUIGenerationResult(
    ProjectFacts Facts,
    EquatableArray<PropertyEntry> Properties,
    EquatableArray<NameRoot> Roots,
    EquatableArray<DiagnosticInfo> Diagnostics,
    int Files,
    int Usages,
    bool EmitExtensions,
    bool EmitApplicationDomain);
