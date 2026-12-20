// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FileDialog.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Development.SampleLibrary;

/// <summary>
/// Texts of a library that is localized on its own: they use the library's own domain and follow the app's language.
/// </summary>
public static class FileDialog
{
    /// <summary>The catalog domain of this library.</summary>
    public const string Domain = Texts.Domain;

    /// <summary>
    /// Gets the title of the dialog marked for translation, without translating it (gettext's N_).
    /// </summary>
    public static LocalizableText OpenCaption => Localizable("Open");

    /// <summary>
    /// Gets the title of the dialog.
    /// </summary>
    /// <returns>The live translation.</returns>
    public static LocalizedText OpenTitle()
    {
        return L("Open");
    }

    /// <summary>
    /// Gets the number of selected files.
    /// </summary>
    /// <param name="count">The number of files.</param>
    /// <returns>The live translation.</returns>
    public static LocalizedPlural FilesSelected(long count)
    {
        return LN($"{count} file selected", $"{count} files selected", count);
    }

    /// <summary>
    /// Gets the connection state, with the enum argument translated.
    /// </summary>
    /// <param name="connection">The connection state.</param>
    /// <returns>The live translation.</returns>
    public static LocalizedText ConnectionStatus(Connection connection)
    {
        return L($"Connection: {connection}");
    }

    /// <summary>
    /// Gets the title of the dialog in the language of an explicit manager, as a one-shot string.
    /// </summary>
    /// <param name="manager">The manager.</param>
    /// <returns>The translation.</returns>
    public static string OpenWith(LocalizationManager manager)
    {
        return For(manager).L("Open");
    }
}
