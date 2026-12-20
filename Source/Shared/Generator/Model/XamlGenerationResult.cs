// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlGenerationResult.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Model;

using Sundew.GetText.Generator.Model;

/// <summary>
/// The resolved output of the WPF or Avalonia generator.
/// </summary>
/// <param name="Facts">The project facts.</param>
/// <param name="Diagnostics">The diagnostics.</param>
/// <param name="ReportDiagnostics">Whether the diagnostics are reported (not in WPF's temporary pass).</param>
/// <param name="Files">The number of XAML files.</param>
/// <param name="Usages">The number of {sgt:Localize} and {sgt:Plural} usages.</param>
/// <param name="EmitLocalize">Whether the library's own Localize is emitted (decision 25).</param>
/// <param name="EmitPlural">Whether the library's own Plural is emitted (decision 25).</param>
/// <param name="EmitApplicationDomain">Whether the application's domain is set by a module initializer.</param>
internal sealed record XamlGenerationResult(
    XamlProjectFacts Facts,
    EquatableArray<DiagnosticInfo> Diagnostics,
    bool ReportDiagnostics,
    int Files,
    int Usages,
    bool EmitLocalize,
    bool EmitPlural,
    bool EmitApplicationDomain);
