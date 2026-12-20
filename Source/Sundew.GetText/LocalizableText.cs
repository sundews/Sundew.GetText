// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizableText.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

/// <summary>
/// A text marked for translation but not looked up yet (gettext's <c>N_</c>): the generated <c>Localizable(...)</c> returns it, and
/// <c>L(...)</c> or <see cref="LocalizationManager.Text(LocalizableText)"/> translates it later in the domain it was marked in.
/// </summary>
/// <param name="Domain">The catalog domain of the assembly that marked the text.</param>
/// <param name="Context">The context (msgctxt), or <see langword="null"/>.</param>
/// <param name="Text">The text (msgid).</param>
public readonly record struct LocalizableText(string Domain, string? Context, string Text)
{
    /// <summary>
    /// Returns the untranslated text.
    /// </summary>
    /// <returns>The <see cref="Text"/>.</returns>
    public override string ToString()
    {
        return this.Text;
    }
}
