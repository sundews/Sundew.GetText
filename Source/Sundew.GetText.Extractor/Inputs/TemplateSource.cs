// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TemplateSource.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Inputs;

/// <summary>
/// Where the template of a set of .po files comes from.
/// </summary>
internal enum TemplateSource
{
    /// <summary>No template is known.</summary>
    None,

    /// <summary>Given with <c>--pot</c>.</summary>
    Option,

    /// <summary>A .pot given as an input.</summary>
    Input,

    /// <summary>The domain's .pot of a project given as (or through) an input.</summary>
    Project,

    /// <summary>Found next to a .po given as an input or with <c>--po</c>.</summary>
    Found,
}
