// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TextUsage.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Resolution;

using System.Collections.Generic;
using Sundew.GetText.Internal;
using Sundew.GetText.WinUI.Generator.Model;

/// <summary>
/// A {sgt:Localize} or {sgt:Plural} usage with a text on an element, and the names of its text as the run time reads them.
/// </summary>
/// <param name="Usage">The usage.</param>
/// <param name="Kind">The extension kind.</param>
/// <param name="Layout">The layout of the text's holes.</param>
/// <param name="Names">The argument names of the text, in argument order.</param>
internal sealed record TextUsage(ExtensionUsage Usage, ExtensionKind Kind, NamedLayout Layout, List<string> Names)
{
    /// <summary>
    /// Gets the text.
    /// </summary>
    public string Text => this.Usage.Values!.Text!;

    /// <summary>
    /// Gets the plural text, or <see langword="null"/> for {sgt:Localize}.
    /// </summary>
    public string? PluralText => this.Kind == ExtensionKind.Plural ? this.Usage.Values!.PluralText ?? string.Empty : null;

    /// <summary>
    /// Gets the context, or <see langword="null"/>.
    /// </summary>
    public string? Context => this.Usage.Values!.Context;

    /// <summary>
    /// Gets the text for messages, such as <c>'{Done} of {Total} files' (Context 'Status')</c>.
    /// </summary>
    public string Where => "'" + this.Text + "'" + (this.PluralText is null ? string.Empty : "/'" + this.PluralText + "'") + (this.Context is null ? string.Empty : " (Context '" + this.Context + "')");
}
