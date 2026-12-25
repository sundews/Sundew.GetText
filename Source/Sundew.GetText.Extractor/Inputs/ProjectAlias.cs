// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ProjectAlias.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Inputs;

/// <summary>
/// A <c>SundewGetTextAlias</c> item of a project as written: <c>&lt;SundewGetTextAlias Include="Tr" As="L" /&gt;</c>, or the other way round.
/// </summary>
/// <param name="Include">The method name, or the shorthand whose arguments the method takes (<c>L</c>, <c>LC</c>, <c>LN</c> or <c>LNC</c>).</param>
/// <param name="As">The other of the two, or <see langword="null"/> when it is missing.</param>
/// <param name="Generate">The <c>Generate</c> of the item, or <see langword="null"/> when it is missing: <c>true</c> when the source generator writes the method.</param>
/// <param name="Path">The full path of the file that defines the item: the project file, or a file it imports, such as Directory.Build.props.</param>
/// <param name="Line">The 1-based line of the item in that file; 1 for an item of an imported file.</param>
/// <param name="Column">The 1-based column of the item in that file; 1 for an item of an imported file.</param>
internal sealed record ProjectAlias(string Include, string? As, string? Generate, string Path, int Line, int Column);
