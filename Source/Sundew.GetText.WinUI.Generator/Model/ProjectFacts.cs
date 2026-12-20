// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ProjectFacts.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Model;

/// <summary>
/// What the generator needs to know about the project besides its XAML.
/// </summary>
/// <param name="HasRuntime">Whether Sundew.GetText.WinUI is referenced (LocalizeExtension resolves).</param>
/// <param name="AssemblyName">The assembly name.</param>
/// <param name="Namespace">The sanitized root namespace; empty for the global namespace.</param>
/// <param name="Domain">The catalog domain: [assembly: LocalizationDomain] or the assembly name.</param>
/// <param name="IsXamlPass1">Whether this is the XamlPreCompile pass, whose diagnostics are not reported.</param>
/// <param name="HasModuleInitializer">Whether ModuleInitializerAttribute is available.</param>
/// <param name="TakenLocalize">The display name of an existing type named Localize in the root namespace, or <see langword="null"/>.</param>
/// <param name="TakenPlural">The display name of an existing type named Plural in the root namespace, or <see langword="null"/>.</param>
internal sealed record ProjectFacts(
    bool HasRuntime,
    string AssemblyName,
    string Namespace,
    string Domain,
    bool IsXamlPass1,
    bool HasModuleInitializer,
    string? TakenLocalize,
    string? TakenPlural);
