// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MoWriter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Infrastructure;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

/// <summary>
/// Writes GNU MO files: little-endian, keys sorted ordinally, no hash table.
/// </summary>
public static class MoWriter
{
    private const uint Magic = 0x950412de;
    private const int HeaderSize = 28;

    /// <summary>
    /// Writes a MO file.
    /// </summary>
    /// <param name="header">The header entry (the translation of the empty msgid), such as "Content-Type: text/plain; charset=UTF-8\n".</param>
    /// <param name="entries">The entries: the key (msgid, or msgctxt + EOT + msgid, with "\0" + msgid_plural for plurals) and its translations.</param>
    /// <param name="encoding">The encoding of the strings; UTF-8 when null.</param>
    /// <returns>The MO file.</returns>
    public static byte[] Write(string header, IEnumerable<KeyValuePair<string, string[]>> entries, Encoding? encoding = null)
    {
        encoding ??= new UTF8Encoding(false);
        var all = new List<KeyValuePair<byte[], byte[]>>
        {
            new(Array.Empty<byte>(), encoding.GetBytes(header)),
        };

        foreach (var entry in entries)
        {
            all.Add(new KeyValuePair<byte[], byte[]>(encoding.GetBytes(entry.Key), encoding.GetBytes(string.Join("\0", entry.Value))));
        }

        all.Sort((x, y) => CompareBytes(x.Key, y.Key));

        var count = all.Count;
        var originalTableOffset = HeaderSize;
        var translationTableOffset = originalTableOffset + (count * 8);
        var stringOffset = translationTableOffset + (count * 8);

        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(Magic);
        writer.Write(0);
        writer.Write(count);
        writer.Write(originalTableOffset);
        writer.Write(translationTableOffset);
        writer.Write(0);
        writer.Write(stringOffset);

        var strings = all.Select(x => x.Key).Concat(all.Select(x => x.Value)).ToList();
        var offsets = new List<int>();
        var position = stringOffset;
        foreach (var value in strings)
        {
            offsets.Add(position);
            position += value.Length + 1;
        }

        for (var i = 0; i < strings.Count; i++)
        {
            writer.Write(strings[i].Length);
            writer.Write(offsets[i]);
        }

        foreach (var value in strings)
        {
            writer.Write(value);
            writer.Write((byte)0);
        }

        writer.Flush();
        return stream.ToArray();
    }

    private static int CompareBytes(byte[] x, byte[] y)
    {
        var length = Math.Min(x.Length, y.Length);
        for (var i = 0; i < length; i++)
        {
            var difference = x[i].CompareTo(y[i]);
            if (difference != 0)
            {
                return difference;
            }
        }

        return x.Length.CompareTo(y.Length);
    }
}
