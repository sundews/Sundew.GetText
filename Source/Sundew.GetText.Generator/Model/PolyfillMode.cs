// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PolyfillMode.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Model;

/// <summary>
/// The value of the SundewGetTextModuleInitializerPolyfill and SundewGetTextCallerArgumentExpressionPolyfill properties.
/// </summary>
internal enum PolyfillMode
{
    /// <summary>Emit the attribute only when the target lacks it and PolySharp will not generate it.</summary>
    Auto,

    /// <summary>Always emit the attribute when the generated code uses it.</summary>
    Always,

    /// <summary>Never emit the attribute: another polyfill generator provides it.</summary>
    Never,
}
