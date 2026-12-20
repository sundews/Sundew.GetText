// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlFile.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------
namespace Sundew.GetText.Avalonia.Generator.Tests.Infrastructure;

/// <summary>
/// A XAML file of a test project, with the SourceItemGroup metadata Avalonia's targets give the AdditionalFiles they add for AvaloniaXaml items.
/// </summary>
/// <param name="Path">The file path.</param>
/// <param name="Text">The XAML.</param>
/// <param name="SourceItemGroup">The SourceItemGroup metadata.</param>
public sealed record XamlFile(string Path, string Text, string SourceItemGroup = "AvaloniaXaml");
