// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ReferencedCatalog.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Model;

/// <summary>
/// A referenced assembly whose generated module initializer registers catalogs, and the public type through which this assembly runs it.
/// </summary>
/// <param name="AssemblyName">The simple name of the referenced assembly.</param>
/// <param name="Domain">The domain the referenced assembly registers its catalogs under.</param>
/// <param name="TypeName">The fully qualified name of the type, with <c>global::</c>.</param>
internal sealed record ReferencedCatalog(string AssemblyName, string Domain, string TypeName);
