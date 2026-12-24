// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ElementArgument.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Model;

/// <summary>
/// A child of <c>&lt;Owner.Arguments&gt;</c> (the element form): its type and its literal Placeholder.
/// </summary>
/// <param name="Owner">The owner type of the property element.</param>
/// <param name="Type">The child's type.</param>
/// <param name="Name">The name it gives, its literal Placeholder, or <see langword="null"/>.</param>
/// <param name="HasUnknownName">Whether its Placeholder is a markup extension or an element, which names it at run time only.</param>
/// <param name="Line">The 1-based line.</param>
/// <param name="Column">The 1-based column.</param>
internal sealed record ElementArgument(XamlTypeName Owner, XamlTypeName Type, string? Name, bool HasUnknownName, int Line, int Column);
