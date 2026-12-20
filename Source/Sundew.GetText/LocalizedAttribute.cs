// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizedAttribute.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;

/// <summary>
/// Sets the translatable text of a member of an enum marked with <see cref="LocalizedEnumAttribute"/>: <c>[Localized("In progress")]</c>.
/// Without it, the text is the member name.
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
public sealed class LocalizedAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizedAttribute"/> class.
    /// </summary>
    /// <param name="text">The text (msgid).</param>
    public LocalizedAttribute(string text)
    {
        this.Text = text;
    }

    /// <summary>
    /// Gets the text (msgid).
    /// </summary>
    public string Text { get; }
}
