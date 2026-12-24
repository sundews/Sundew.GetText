// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MoFileParser.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Loaders;

using System;
using System.Buffers.Binary;
#if DEBUG
using System.Diagnostics;
#endif
using System.IO;
using System.Text;

/// <summary>
/// MO file format parser.
/// See http://www.gnu.org/software/gettext/manual/html_node/MO-Files.html.
/// </summary>
/// <remarks>
/// The strings are decoded with the charset of the catalog's Content-Type header, and as UTF-8 when it names none. The header itself is read
/// as UTF-8, which is compatible with US-ASCII as the MO specification requires.
/// </remarks>
internal static class MoFileParser
{
    /// <summary>
    /// MO file format magic number.
    /// </summary>
    private const uint MoFileMagic = 0x950412de;

    private const ushort MaxSupportedVersion = 1;

    private static readonly char[] NullValue = { '\0' };

    private struct StringOffsetTable
    {
        public int Length;
        public int Offset;
    }

    /// <summary>
    /// Parses a GNU MO file from the given stream and loads all available data.
    /// </summary>
    /// <remarks>
    /// http://www.gnu.org/software/gettext/manual/html_node/MO-Files.html.
    /// </remarks>
    /// <param name="stream">Stream that contains binary data in the MO file format.</param>
    /// <returns>Parsed file data.</returns>
    public static MoFile Parse(Stream stream)
    {
#if DEBUG
        Trace.WriteLine("Trying to parse a MO file stream...", "GetText");
#endif

        if (stream == null || stream.Length < 20)
        {
            throw new ArgumentException("Stream can not be null or less than 20 bytes long.");
        }

        using (ReadOnlyStream readOnlyStream = new ReadOnlyStream(stream))
        {
            BinaryReader reader = new BinaryReader(readOnlyStream, Encoding.UTF8, true);
            try
            {
                uint magicNumber = reader.ReadUInt32();
                if (magicNumber != MoFileMagic)
                {
                    // System.IO.BinaryReader does not respect machine endianness and always uses LittleEndian
                    // So we need to detect and read BigEendian files by ourselves
                    if (BinaryPrimitives.ReverseEndianness(magicNumber) == MoFileMagic)
                    {
#if DEBUG
                        Trace.WriteLine("BigEndian file detected. Switching readers...", "GetText");
#endif
                        ((IDisposable)reader).Dispose();
                        reader = new BigEndianBinaryReader(readOnlyStream, Encoding.UTF8, true);
                    }
                    else
                    {
                        throw new ArgumentException("Invalid stream: can not find MO file magic number.");
                    }
                }

                int revision = reader.ReadInt32();
                MoFile parsedFile = new MoFile(new Version(revision >> 16, revision & 0xffff), Encoding.UTF8);

#if DEBUG
                Trace.WriteLine($"MO File Revision: {parsedFile.FormatRevision.Major}.{parsedFile.FormatRevision.Minor}.", "GetText");
#endif

                if (parsedFile.FormatRevision.Major > MaxSupportedVersion)
                {
                    throw new CatalogLoadingException($"Unsupported MO file major revision: {parsedFile.FormatRevision.Major}.");
                }

                int stringCount = reader.ReadInt32();
                int originalTableOffset = reader.ReadInt32();
                int translationTableOffset = reader.ReadInt32();

                // Each string has an entry of 8 bytes in each of the two tables, so a count the stream cannot hold is a corrupt file.
                if (stringCount < 0 || (long)stringCount * 16 > stream.Length)
                {
                    throw new CatalogLoadingException($"Invalid MO file: the string count {stringCount} does not fit a file of {stream.Length} bytes.");
                }

                // We don't support hash tables and system dependent segments.
#if DEBUG
                Trace.WriteLine($"MO File contains {stringCount} strings.", "GetText");
#endif

                StringOffsetTable[] originalTable = new StringOffsetTable[stringCount];
                StringOffsetTable[] translationTable = new StringOffsetTable[stringCount];

#if DEBUG
                Trace.WriteLine($"Trying to parse strings using encoding \"{parsedFile.Encoding}\"...", "GetText");
#endif

                reader.BaseStream.Seek(originalTableOffset, SeekOrigin.Begin);
                for (int i = 0; i < stringCount; i++)
                {
                    originalTable[i].Length = reader.ReadInt32();
                    originalTable[i].Offset = reader.ReadInt32();
                }

                reader.BaseStream.Seek(translationTableOffset, SeekOrigin.Begin);
                for (int i = 0; i < stringCount; i++)
                {
                    translationTable[i].Length = reader.ReadInt32();
                    translationTable[i].Offset = reader.ReadInt32();
                }

                for (int i = 0; i < stringCount; i++)
                {
                    string[] originalStrings = ReadStrings(reader, originalTable[i].Offset, originalTable[i].Length, parsedFile.Encoding);
                    string[] translatedStrings = ReadStrings(reader, translationTable[i].Offset, translationTable[i].Length, parsedFile.Encoding);

                    if (originalStrings.Length == 0 || translatedStrings.Length == 0)
                    {
                        continue;
                    }

                    if (originalStrings[0].Length == 0)
                    {
                        // MO file meta data processing
                        parsedFile.AddHeaders(translatedStrings[0]);

                        if (parsedFile.Headers.ContainsKey("Content-Type"))
                        {
                            try
                            {
                                ContentType contentType = new ContentType(parsedFile.Headers["Content-Type"]);
                                if (!string.IsNullOrEmpty(contentType.CharSet))
                                {
                                    parsedFile.Encoding = CatalogEncoding.Get(contentType.CharSet);
#if DEBUG
                                    Trace.WriteLine($"File encoding switched to \"{parsedFile.Encoding}\" (\"{contentType.CharSet}\" requested).", "GetText");
#endif
                                }
                            }
                            catch (CatalogLoadingException)
                            {
                                throw;
                            }
                            catch (Exception exception)
                            {
                                throw new CatalogLoadingException($"Unable to change parser encoding using the Content-Type header: \"{exception.Message}\".", exception);
                            }
                        }
                    }

                    parsedFile.Translations.Add(originalStrings[0], translatedStrings);
                }

#if DEBUG
                Trace.WriteLine("String parsing completed.", "GetText");
#endif
                return parsedFile;
            }
            finally
            {
                ((IDisposable)reader).Dispose();
            }
        }
    }

    private static string[] ReadStrings(BinaryReader reader, int offset, int length, Encoding encoding)
    {
        reader.BaseStream.Seek(offset, SeekOrigin.Begin);
        byte[] stringBytes = reader.ReadBytes(length);
        return encoding.GetString(stringBytes, 0, stringBytes.Length).Split(NullValue);
    }
}
