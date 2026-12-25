// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OtherProjectWrapper.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Analysis;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

/// <summary>
/// A wrapper method of another project that has the name of an alias of this project, and looks its texts up in the domain of the other one.
/// </summary>
/// <param name="Alias">The roles of its parameters.</param>
/// <param name="Kind">The shorthand it is an alias of.</param>
/// <param name="Domain">The domain of the other project.</param>
/// <param name="HasOwn">Whether this project has a wrapper of the same name itself.</param>
/// <param name="OwnTypes">The types that declare this project's wrappers of the name, the generated Texts first; empty also when the wrapper is a local function.</param>
internal sealed record OtherProjectWrapper(AliasMethod Alias, AliasKind Kind, string Domain, bool HasOwn, ImmutableArray<INamedTypeSymbol> OwnTypes);
