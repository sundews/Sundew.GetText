// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ProjectAlias.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Inputs;

/// <summary>
/// A <c>SundewGetTextAlias</c> item of a project: <c>&lt;SundewGetTextAlias Include="Tr" As="L" /&gt;</c>.
/// </summary>
/// <param name="Name">The method name.</param>
/// <param name="As">The shorthand whose arguments the method takes (<c>L</c>, <c>LC</c>, <c>LN</c> or <c>LNC</c>), as written, or <see langword="null"/>.</param>
/// <param name="Path">The full path of the file that defines the item: the project file, or a file it imports, such as Directory.Build.props.</param>
/// <param name="Line">The 1-based line of the item in that file; 1 for an item of an imported file.</param>
/// <param name="Column">The 1-based column of the item in that file; 1 for an item of an imported file.</param>
internal sealed record ProjectAlias(string Name, string? As, string Path, int Line, int Column);
