// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GeneratedAlias.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Model;

using Sundew.GetText.Generator.Analysis;

/// <summary>
/// A wrapper method that is generated into Texts: <c>&lt;SundewGetTextAlias Include="Tr" As="L" Generate="true" /&gt;</c>.
/// </summary>
/// <param name="Name">The name of the method.</param>
/// <param name="Kind">The shorthand whose overloads it has.</param>
internal sealed record GeneratedAlias(string Name, AliasKind Kind);
