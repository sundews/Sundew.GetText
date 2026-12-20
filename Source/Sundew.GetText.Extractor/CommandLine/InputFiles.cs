// --------------------------------------------------------------------------------------------------------------------
// <copyright file="InputFiles.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.CommandLine;

using System;
using System.Globalization;
using System.IO;
using System.Text;
using Sundew.GetText.Extractor.Po;

/// <summary>
/// Reads the PO and POT files of the verbs, turning a file that cannot be read into an input error (exit 2) that names it.
/// </summary>
internal static class InputFiles
{
    private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);
    private static readonly byte[] Utf8ByteOrderMark = { 0xEF, 0xBB, 0xBF };

    /// <summary>
    /// Reads a PO or POT file.
    /// </summary>
    /// <param name="path">The full path.</param>
    /// <returns>The file.</returns>
    /// <exception cref="SgxInputException">The file cannot be read or is not a valid UTF-8 PO file.</exception>
    public static PoFile Read(string path)
    {
        return Read(path, ReadBytes(path));
    }

    /// <summary>
    /// Reads a PO or POT file from its bytes.
    /// </summary>
    /// <param name="path">The full path, for errors.</param>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The file.</returns>
    /// <exception cref="SgxInputException">The bytes are not a valid UTF-8 PO file.</exception>
    public static PoFile Read(string path, byte[] bytes)
    {
        return Read(path, bytes, false);
    }

    /// <summary>
    /// Reads a PO or POT file from its bytes, optionally allowing one key on several active entries.
    /// </summary>
    /// <param name="path">The full path, for errors.</param>
    /// <param name="bytes">The bytes.</param>
    /// <param name="allowDuplicateKeys">Whether active entries may share a key (a translator's delta).</param>
    /// <returns>The file.</returns>
    /// <exception cref="SgxInputException">The bytes are not a valid UTF-8 PO file.</exception>
    public static PoFile Read(string path, byte[] bytes, bool allowDuplicateKeys)
    {
        string text;
        try
        {
            text = StrictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException exception)
        {
            throw new SgxInputException(path + ": the file is not UTF-8.", exception);
        }

        try
        {
            return PoReader.Read(text, allowDuplicateKeys);
        }
        catch (PoFormatException exception)
        {
            throw new SgxInputException(path + "(" + exception.LineNumber.ToString(CultureInfo.InvariantCulture) + "): " + exception.Message, exception);
        }
    }

    /// <summary>
    /// Reads the bytes of a file.
    /// </summary>
    /// <param name="path">The full path.</param>
    /// <returns>The bytes.</returns>
    /// <exception cref="SgxInputException">The file cannot be read.</exception>
    public static byte[] ReadBytes(string path)
    {
        try
        {
            return File.ReadAllBytes(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new SgxInputException(path + ": " + exception.Message, exception);
        }
    }

    /// <summary>
    /// Writes a file only when its bytes differ from the file there.
    /// </summary>
    /// <param name="path">The full path.</param>
    /// <param name="bytes">The bytes.</param>
    /// <returns><see langword="true"/> when the file was written.</returns>
    /// <exception cref="SgxInputException">The file cannot be written.</exception>
    public static bool WriteIfChanged(string path, byte[] bytes)
    {
        if (File.Exists(path) && ReadBytes(path).AsSpan().SequenceEqual(bytes))
        {
            return false;
        }

        Write(path, bytes);
        return true;
    }

    /// <summary>
    /// Writes a text file (a .po, .pot or manifest, LF line ends) only when its text differs from the file there; a file there keeps its
    /// own line ends and byte order mark (<see cref="IsSameText"/>).
    /// </summary>
    /// <param name="path">The full path.</param>
    /// <param name="text">The text as UTF-8 bytes with LF line ends.</param>
    /// <returns><see langword="true"/> when the file was written.</returns>
    /// <exception cref="SgxInputException">The file cannot be read or written.</exception>
    public static bool WriteTextIfChanged(string path, byte[] text)
    {
        var existing = File.Exists(path) ? ReadBytes(path) : null;
        if (existing != null && IsSameText(existing, text))
        {
            return false;
        }

        Write(path, MatchLineEnds(text, existing));
        return true;
    }

    /// <summary>
    /// Determines whether the bytes of a text file hold the given text: equal bytes, or equal once a leading byte order mark is dropped and
    /// CR LF is read as LF. A checkout with <c>core.autocrlf</c> gives CR LF; a PO file holds no CR otherwise (gettext writes it as
    /// <c>\r</c>).
    /// </summary>
    /// <param name="existing">The bytes of the file.</param>
    /// <param name="text">The text as UTF-8 bytes with LF line ends.</param>
    /// <returns><see langword="true"/> when the text is the same.</returns>
    public static bool IsSameText(byte[] existing, byte[] text)
    {
        if (existing.AsSpan().SequenceEqual(text))
        {
            return true;
        }

        var span = existing.AsSpan();
        if (span.StartsWith(Utf8ByteOrderMark))
        {
            span = span.Slice(Utf8ByteOrderMark.Length);
        }

        var position = 0;
        for (var index = 0; index < span.Length; index++)
        {
            if (span[index] == (byte)'\r' && index + 1 < span.Length && span[index + 1] == (byte)'\n')
            {
                continue;
            }

            if (position >= text.Length || text[position] != span[index])
            {
                return false;
            }

            position++;
        }

        return position == text.Length;
    }

    /// <summary>
    /// Gives text the line ends and byte order mark of the file it replaces: CR LF when the file's first line ends with CR LF.
    /// </summary>
    /// <param name="text">The text as UTF-8 bytes with LF line ends.</param>
    /// <param name="existing">The bytes of the file it replaces, or <see langword="null"/>.</param>
    /// <returns>The bytes to write.</returns>
    public static byte[] MatchLineEnds(byte[] text, byte[]? existing)
    {
        if (existing is null)
        {
            return text;
        }

        var hasByteOrderMark = existing.AsSpan().StartsWith(Utf8ByteOrderMark);
        var lineFeed = Array.IndexOf(existing, (byte)'\n');
        var crlf = lineFeed > 0 && existing[lineFeed - 1] == (byte)'\r';
        if (!hasByteOrderMark && !crlf)
        {
            return text;
        }

        using var stream = new MemoryStream(text.Length + 64);
        if (hasByteOrderMark)
        {
            stream.Write(Utf8ByteOrderMark);
        }

        foreach (var value in text)
        {
            if (crlf && value == (byte)'\n')
            {
                stream.WriteByte((byte)'\r');
            }

            stream.WriteByte(value);
        }

        return stream.ToArray();
    }

    /// <summary>
    /// Writes a file so that it is never left half-written: to a temporary file in the same folder, then moved over the file.
    /// </summary>
    /// <param name="path">The full path.</param>
    /// <param name="bytes">The bytes.</param>
    /// <exception cref="SgxInputException">The file cannot be written: locked, read-only, or on a missing drive.</exception>
    public static void Write(string path, byte[] bytes)
    {
        string? temporary = null;
        try
        {
            var folder = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            temporary = Path.Combine(folder ?? string.Empty, "." + Path.GetFileName(path) + "." + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture).Substring(0, 8) + ".sgx-tmp");
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes);
                stream.Flush(true);
            }

            File.Move(temporary, path, true);
            temporary = null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            throw new SgxInputException("cannot write " + path + ": " + exception.Message, exception);
        }
        finally
        {
            if (temporary != null)
            {
                TryDelete(temporary);
            }
        }
    }

    /// <summary>
    /// Runs a write or delete and prints why it failed (an <see cref="SgxInputException"/>), so the other files are still written.
    /// </summary>
    /// <param name="write">The write.</param>
    /// <param name="environment">The environment.</param>
    /// <returns><see langword="true"/> when it succeeded.</returns>
    public static bool TryRun(Action write, SgxEnvironment environment)
    {
        try
        {
            write();
            return true;
        }
        catch (SgxInputException exception)
        {
            environment.Error.WriteLine("sgx: " + exception.Message);
            return false;
        }
    }

    /// <summary>
    /// Deletes a file.
    /// </summary>
    /// <param name="path">The full path.</param>
    /// <exception cref="SgxInputException">The file cannot be deleted.</exception>
    public static void Delete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new SgxInputException("cannot delete " + path + ": " + exception.Message, exception);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The temporary file stays; the error that matters was reported.
        }
    }
}
