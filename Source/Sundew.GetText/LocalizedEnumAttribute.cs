// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizedEnumAttribute.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;

/// <summary>
/// Marks an enum whose member texts are translated: a source generator emits the texts (each member's <see cref="LocalizedAttribute"/>
/// text or its name, with the enum's type name as context) and registers them. Other enums show their member names.
/// </summary>
[AttributeUsage(AttributeTargets.Enum)]
public sealed class LocalizedEnumAttribute : Attribute
{
}
