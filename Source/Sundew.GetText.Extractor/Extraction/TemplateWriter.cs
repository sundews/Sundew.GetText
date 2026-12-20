// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TemplateWriter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction;

using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Sundew.GetText.Extractor.CommandLine;
using Sundew.GetText.Extractor.Po;

/// <summary>
/// Writes a .pot so that it changes only when its entries do: the POT-Creation-Date moves only then.
/// </summary>
internal static class TemplateWriter
{
    private static readonly Regex DateFormat = new Regex("^[0-9]{4}-[0-9]{2}-[0-9]{2} [0-9]{2}:[0-9]{2}[+-][0-9]{4}$", RegexOptions.CultureInvariant);

    /// <summary>
    /// Gets the date to write when entries changed: <c>--creation-date</c>, else <c>SOURCE_DATE_EPOCH</c>, else now, in UTC.
    /// </summary>
    /// <param name="creationDate">The <c>--creation-date</c> value, or <see langword="null"/>.</param>
    /// <param name="environment">The environment.</param>
    /// <returns>The date as gettext writes it.</returns>
    /// <exception cref="SgxInputException">A value is not a date.</exception>
    public static string GetCreationDate(string? creationDate, SgxEnvironment environment)
    {
        if (creationDate != null)
        {
            if (!DateFormat.IsMatch(creationDate))
            {
                throw new SgxInputException("--creation-date '" + creationDate + "' is not of the form yyyy-MM-dd HH:mm+zzzz.");
            }

            return creationDate;
        }

        var epoch = environment.GetVariable("SOURCE_DATE_EPOCH");
        if (!string.IsNullOrEmpty(epoch))
        {
            if (!long.TryParse(epoch, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds))
            {
                throw new SgxInputException("SOURCE_DATE_EPOCH '" + epoch + "' is not a number of seconds.");
            }

            return Format(DateTimeOffset.FromUnixTimeSeconds(seconds));
        }

        return Format(environment.GetUtcNow());
    }

    /// <summary>
    /// Formats a date as gettext writes it, in UTC.
    /// </summary>
    /// <param name="date">The date.</param>
    /// <returns>The text.</returns>
    public static string Format(DateTimeOffset date)
    {
        return date.ToUniversalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "+0000";
    }

    /// <summary>
    /// Renders a .pot and decides whether it changes: rendered with the existing file's POT-Creation-Date first, and with the new date
    /// only when the text differs. The text is compared as <see cref="InputFiles.IsSameText"/> does, so a .pot checked out with CR LF
    /// is unchanged, and keeps its line ends when it changes.
    /// </summary>
    /// <param name="path">The path of the .pot.</param>
    /// <param name="build">Builds the .pot with a POT-Creation-Date.</param>
    /// <param name="creationDate">The date when entries changed.</param>
    /// <returns>The bytes to write, or <see langword="null"/> when the file stays as it is.</returns>
    /// <exception cref="SgxInputException">The existing .pot cannot be read.</exception>
    public static byte[]? Render(string path, Func<string, PoFile> build, string creationDate)
    {
        byte[]? existing = File.Exists(path) ? InputFiles.ReadBytes(path) : null;
        if (existing != null)
        {
            var oldDate = TryGetCreationDate(existing);
            if (oldDate != null)
            {
                var rendered = PoWriter.GetBytes(build(oldDate));
                if (InputFiles.IsSameText(existing, rendered))
                {
                    return null;
                }
            }
        }

        var file = build(creationDate);
        if (existing is null && file.Entries.Count == 0)
        {
            // A .pot with no entries is written only when one existed before (U26).
            return null;
        }

        var bytes = PoWriter.GetBytes(file);
        return existing != null && InputFiles.IsSameText(existing, bytes) ? null : InputFiles.MatchLineEnds(bytes, existing);
    }

    private static string? TryGetCreationDate(byte[] bytes)
    {
        try
        {
            var file = PoReader.Read(new System.Text.UTF8Encoding(false).GetString(bytes));
            return file.Header is null ? null : file.HeaderFields.Get("POT-Creation-Date");
        }
        catch (PoFormatException)
        {
            return null;
        }
    }
}
