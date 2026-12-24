// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ICatalog.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

/// <summary>
/// Represents a Gettext catalog instance.
/// </summary>
public interface ICatalog
{
    /// <summary>
    /// Returns <paramref name="text"/> translated into the selected language.
    /// Similar to <c>gettext</c> function.
    /// </summary>
    /// <param name="text">Text to translate.</param>
    /// <returns>Translated text.</returns>
    string GetString(string text);

    /// <summary>
    /// Returns <paramref name="text"/> translated into the selected language.
    /// Similar to <c>gettext</c> function.
    /// </summary>
    /// <param name="text">Text to translate.</param>
    /// <returns>Translated text.</returns>
    string GetString(LocalizeFormat text);

    /// <summary>
    /// Returns <paramref name="text"/> translated into the selected language.
    /// Similar to <c>gettext</c> function.
    /// </summary>
    /// <param name="text">Text to translate.</param>
    /// <param name="args">Optional arguments for <see cref="string.Format(string, object[])"/> method.</param>
    /// <returns>Translated text.</returns>
    string GetString(string text, params object?[] args);

    /// <summary>
    /// Returns the plural form for <paramref name="n"/> of the translation of <paramref name="text"/>, formatted with <paramref name="n"/>.
    /// Similar to <c>ngettext</c> function.
    /// </summary>
    /// <remarks>
    /// <c>{0}</c> in the text is <paramref name="n"/>. For a text with other arguments, pass them to
    /// <see cref="GetPluralString(string, string, long, object[])"/>.
    /// A translation that is not a valid composite format for one argument does not throw: the untranslated text is formatted instead, and
    /// when that is not valid either, the translation is returned unformatted.
    /// </remarks>
    /// <param name="text">Singular form of message to translate.</param>
    /// <param name="pluralText">Plural form of message to translate.</param>
    /// <param name="n">Value that determines the plural form.</param>
    /// <returns>Translated text.</returns>
    string GetPluralString(string text, string pluralText, long n);

    /// <summary>
    /// Returns the plural form for <paramref name="n"/> of the translation of <paramref name="text"/>.
    /// Similar to <c>ngettext</c> function.
    /// </summary>
    /// <param name="text">Singular form of message to translate.</param>
    /// <param name="pluralText">Plural form of message to translate.</param>
    /// <param name="n">Value that determines the plural form.</param>
    /// <returns>Translated text.</returns>
    string GetPluralString(LocalizeFormat text, LocalizeFormat pluralText, long n);

    /// <summary>
    /// Returns the plural form for <paramref name="n"/> of the translation of <paramref name="text"/>.
    /// Similar to <c>ngettext</c> function.
    /// </summary>
    /// <param name="text">Singular form of message to translate.</param>
    /// <param name="pluralText">Plural form of message to translate.</param>
    /// <param name="n">Value that determines the plural form.</param>
    /// <param name="args">Optional arguments for <see cref="string.Format(string, object[])"/> method.</param>
    /// <returns>Translated text.</returns>
    string GetPluralString(string text, string pluralText, long n, params object?[] args);

    /// <summary>
    /// Returns <paramref name="text"/> translated into the selected language using given <paramref name="context"/>.
    /// Similar to <c>pgettext</c> function.
    /// </summary>
    /// <param name="context">Context.</param>
    /// <param name="text">Text to translate.</param>
    /// <returns>Translated text.</returns>
    string GetParticularString(string context, string text);

    /// <summary>
    /// Returns <paramref name="text"/> translated into the selected language using given <paramref name="context"/>.
    /// Similar to <c>pgettext</c> function.
    /// </summary>
    /// <param name="context">Context.</param>
    /// <param name="text">Text to translate.</param>
    /// <returns>Translated text.</returns>
    string GetParticularString(string context, LocalizeFormat text);

    /// <summary>
    /// Returns <paramref name="text"/> translated into the selected language using given <paramref name="context"/>.
    /// Similar to <c>pgettext</c> function.
    /// </summary>
    /// <param name="context">Context.</param>
    /// <param name="text">Text to translate.</param>
    /// <param name="args">Optional arguments for <see cref="string.Format(string, object[])"/> method.</param>
    /// <returns>Translated text.</returns>
    string GetParticularString(string context, string text, params object?[] args);

    /// <summary>
    /// Returns the plural form for <paramref name="n"/> of the translation of <paramref name="text"/> using given <paramref name="context"/>,
    /// formatted with <paramref name="n"/>.
    /// Similar to <c>npgettext</c> function.
    /// </summary>
    /// <remarks>
    /// <c>{0}</c> in the text is <paramref name="n"/>. For a text with other arguments, pass them to
    /// <see cref="GetParticularPluralString(string, string, string, long, object[])"/>.
    /// A translation that is not a valid composite format for one argument does not throw: the untranslated text is formatted instead, and
    /// when that is not valid either, the translation is returned unformatted.
    /// </remarks>
    /// <param name="context">Context.</param>
    /// <param name="text">Singular form of message to translate.</param>
    /// <param name="pluralText">Plural form of message to translate.</param>
    /// <param name="n">Value that determines the plural form.</param>
    /// <returns>Translated text.</returns>
    string GetParticularPluralString(string context, string text, string pluralText, long n);

    /// <summary>
    /// Returns the plural form for <paramref name="n"/> of the translation of <paramref name="text"/> using given <paramref name="context"/>.
    /// Similar to <c>npgettext</c> function.
    /// </summary>
    /// <param name="context">Context.</param>
    /// <param name="text">Singular form of message to translate.</param>
    /// <param name="pluralText">Plural form of message to translate.</param>
    /// <param name="n">Value that determines the plural form.</param>
    /// <returns>Translated text.</returns>
    string GetParticularPluralString(string context, LocalizeFormat text, LocalizeFormat pluralText, long n);

    /// <summary>
    /// Returns the plural form for <paramref name="n"/> of the translation of <paramref name="text"/> using given <paramref name="context"/>.
    /// Similar to <c>npgettext</c> function.
    /// </summary>
    /// <param name="context">Context.</param>
    /// <param name="text">Singular form of message to translate.</param>
    /// <param name="pluralText">Plural form of message to translate.</param>
    /// <param name="n">Value that determines the plural form.</param>
    /// <param name="args">Optional arguments for <see cref="string.Format(string, object[])"/> method.</param>
    /// <returns>Translated text.</returns>
    string GetParticularPluralString(string context, string text, string pluralText, long n, params object?[] args);
}