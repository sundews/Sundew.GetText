// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogEncoding.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Loaders;

using System;
using System.Globalization;
using System.Text;

/// <summary>
/// Gets the encoding of a catalog.
/// </summary>
internal static class CatalogEncoding
{
    /// <summary>
    /// Gets the encoding of a charset. A code page charset, such as KOI8-R or CP1251, is known only after the application registered
    /// the code page encodings once at startup, before the first translation: <c>Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)</c>
    /// (System.Text; part of .NET 8 and later, and of the System.Text.Encoding.CodePages package). The parsers never register it themselves,
    /// so that applications with UTF-8 catalogs do not pay for the code page tables.
    /// </summary>
    /// <param name="charset">The charset.</param>
    /// <returns>The encoding.</returns>
    /// <exception cref="CatalogLoadingException">.NET does not know the charset; the message says how to register the code page encodings.</exception>
    public static Encoding Get(string charset)
    {
        try
        {
            return Encoding.GetEncoding(charset);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException)
        {
            return TryGetCodePage(charset) ?? throw new CatalogLoadingException(
                $"The charset \"{charset}\" of the catalog is not supported. For a code page charset such as KOI8-R or CP1251, register the code page encodings once at startup, before the first translation: Encoding.RegisterProvider(CodePagesEncodingProvider.Instance) (System.Text; part of .NET 8 and later, and of the System.Text.Encoding.CodePages package). If they are registered, .NET does not know the charset, so convert the catalog to UTF-8. {exception.Message}",
                exception);
        }
    }

    /// <summary>
    /// Gets the encoding of a charset with GNU gettext's name for a Windows code page, such as CP1251. .NET knows most of them only by its own
    /// names, such as windows-1251, which msgfmt refuses.
    /// </summary>
    private static Encoding? TryGetCodePage(string charset)
    {
        const string prefix = "CP";
        if (!charset.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !int.TryParse(charset.Substring(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var codePage) || codePage == 0)
        {
            return null;
        }

        try
        {
            return Encoding.GetEncoding(codePage);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException)
        {
            return null;
        }
    }
}
