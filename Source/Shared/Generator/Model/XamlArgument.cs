// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlArgument.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Model;

/// <summary>
/// An argument of a markup extension usage.
/// </summary>
/// <param name="Index">The argument index: positional values from 0, then the Arguments content, ArgumentN at N.</param>
/// <param name="Source">Where the argument is written.</param>
/// <param name="Value">The value.</param>
/// <param name="Line">The 1-based line.</param>
/// <param name="Column">The 1-based column.</param>
internal sealed record XamlArgument(int Index, XamlArgumentSource Source, XamlValue Value, int Line, int Column)
{
    /// <summary>
    /// Gets a description for messages, such as <c>Argument1={Binding Done}</c>.
    /// </summary>
    public string What => this.Source switch
    {
        XamlArgumentSource.Property => "Argument" + this.Index + "=" + this.Value.Raw,
        XamlArgumentSource.Content => "the content argument " + this.Value.Raw,
        _ => "the argument " + this.Value.Raw,
    };
}
