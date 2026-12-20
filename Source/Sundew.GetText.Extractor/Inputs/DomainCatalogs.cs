// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DomainCatalogs.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Inputs;

using System.Collections.Generic;

/// <summary>
/// The template of a domain and the .po files that translate it.
/// </summary>
/// <param name="PotPath">The full path of the .pot, which may not exist; <see langword="null"/> when no template is known.</param>
/// <param name="PotSource">Where the template comes from.</param>
/// <param name="PoPaths">The full paths of the .po files, sorted ordinally.</param>
internal sealed record DomainCatalogs(string? PotPath, TemplateSource PotSource, IReadOnlyList<string> PoPaths);
