// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlProjectFacts.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Model;

/// <summary>
/// What the generator needs to know about the project besides its XAML.
/// </summary>
/// <param name="HasRuntime">Whether the platform's Sundew.GetText runtime is referenced (LocalizeExtension resolves).</param>
/// <param name="AssemblyName">The assembly name.</param>
/// <param name="Namespace">The sanitized root namespace; empty for the global namespace.</param>
/// <param name="Domain">The catalog domain: [assembly: LocalizationDomain] or the assembly name.</param>
/// <param name="HasModuleInitializer">Whether ModuleInitializerAttribute is available.</param>
/// <param name="TakenLocalize">SGT3013 for an existing type named Localize in the root namespace, or <see langword="null"/>.</param>
/// <param name="TakenPlural">SGT3013 for an existing type named Plural in the root namespace, or <see langword="null"/>.</param>
internal sealed record XamlProjectFacts(
    bool HasRuntime,
    string AssemblyName,
    string Namespace,
    string Domain,
    bool HasModuleInitializer,
    DiagnosticInfo? TakenLocalize,
    DiagnosticInfo? TakenPlural);
