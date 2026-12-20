// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlFile.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Tests.Infrastructure;

/// <summary>
/// A XAML file of a test project, with the metadata the package's buildTransitive targets give it.
/// </summary>
/// <param name="Path">The file path.</param>
/// <param name="Text">The XAML.</param>
/// <param name="Uri">The SundewGetTextUri metadata, or <see langword="null"/> for none.</param>
/// <param name="IsApplication">The SundewGetTextIsApplication metadata.</param>
public sealed record XamlFile(string Path, string Text, string? Uri, bool IsApplication = false);
