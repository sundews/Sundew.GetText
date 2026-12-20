// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlFile.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Generator.Tests.Infrastructure;

/// <summary>
/// A XAML file of a test project, as the package's buildTransitive targets give it to the generator: its path and text, no metadata.
/// </summary>
/// <param name="Path">The file path.</param>
/// <param name="Text">The XAML.</param>
public sealed record XamlFile(string Path, string Text);
