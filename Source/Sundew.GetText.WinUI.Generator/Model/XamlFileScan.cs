// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlFileScan.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Model;

using Sundew.GetText.Generator.Model;

/// <summary>
/// What the generator reads from one XAML file; pure XML work without the compilation, so it caches per file.
/// </summary>
/// <param name="FilePath">The file path.</param>
/// <param name="Uri">The ms-appx URI from the SundewGetTextUri metadata, or <see langword="null"/>.</param>
/// <param name="IsApplication">Whether the file is the ApplicationDefinition (or its root is an Application).</param>
/// <param name="Root">The root, or <see langword="null"/> when the file could not be parsed.</param>
/// <param name="Elements">The elements with markup extension usages or arguments.</param>
/// <param name="Error">Why the file could not be parsed, or <see langword="null"/>.</param>
/// <param name="ErrorLine">The 1-based line of the error.</param>
/// <param name="ErrorColumn">The 1-based column of the error.</param>
internal sealed record XamlFileScan(
    string FilePath,
    string? Uri,
    bool IsApplication,
    XamlRootInfo? Root,
    EquatableArray<XamlElementScan> Elements,
    string? Error,
    int ErrorLine,
    int ErrorColumn);
