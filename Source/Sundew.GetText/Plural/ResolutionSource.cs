// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ResolutionSource.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural;

/// <summary>
/// Where <see cref="PluralRules"/> found the evaluator of a formula. Used by tests and the NativeAOT tester through <see cref="PluralRules.GetSource"/>.
/// </summary>
internal enum ResolutionSource
{
    /// <summary>A method registered by generated code (<see cref="PluralRules.Register"/>).</summary>
    Registered,

    /// <summary>A built-in method for a standard gettext formula.</summary>
    BuiltIn,

    /// <summary>Nested delegates compiled at run time from the parsed formula.</summary>
    Compiled,
}
