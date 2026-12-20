// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TargetKind.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Tests.Infrastructure;

/// <summary>
/// The framework a test compilation targets.
/// </summary>
public enum TargetKind
{
    /// <summary>net10.0: the test process' own framework, with ModuleInitializerAttribute.</summary>
    Net10,

    /// <summary>netstandard2.1: no ModuleInitializerAttribute; references the core's netstandard2.1 build.</summary>
    NetStandard21,
}
