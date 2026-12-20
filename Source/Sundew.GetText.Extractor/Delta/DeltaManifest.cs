// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DeltaManifest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Delta;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Sundew.GetText.Extractor.Po;

/// <summary>
/// The manifest next to a delta (<c>da.delta.json</c>) [plan]: the .po it was cut from and, per exported entry, the base hash and the
/// state the translator got. Import works from it when a translation tool strips the <c>#. sgx-base</c> comments.
/// </summary>
/// <param name="Po">The .po the delta was exported from, relative to the manifest, with <c>/</c>.</param>
/// <param name="Language">The <c>Language</c> of the .po, or <see langword="null"/>.</param>
/// <param name="PluralForms">The <c>Plural-Forms</c> of the .po, or <see langword="null"/>.</param>
/// <param name="PluralCount">nplurals.</param>
/// <param name="PotCreationDate">The <c>POT-Creation-Date</c> of the .po, or <see langword="null"/>.</param>
/// <param name="Entries">The exported entries in file order.</param>
/// <param name="Id">The identity of the export (<see cref="ComputeId"/>), also in the delta's <c>X-Sgx-Delta-Id</c>; <see langword="null"/>
/// in a manifest without one.</param>
internal sealed record DeltaManifest(string Po, string? Language, string? PluralForms, int PluralCount, string? PotCreationDate, IReadOnlyList<DeltaManifestEntry> Entries, string? Id)
{
    /// <summary>The format version written and understood.</summary>
    public const int FormatVersion = 1;

    /// <summary>
    /// Reads a manifest.
    /// </summary>
    /// <param name="path">The path, for errors.</param>
    /// <param name="bytes">The UTF-8 bytes.</param>
    /// <returns>The manifest.</returns>
    /// <exception cref="SgxInputException">The file is not a manifest sgx can read.</exception>
    public static DeltaManifest Read(string path, byte[] bytes)
    {
        try
        {
            // A manifest saved again by an editor may start with a byte order mark, which JsonDocument does not take.
            var json = bytes.AsMemory();
            if (json.Span.StartsWith(new byte[] { 0xEF, 0xBB, 0xBF }))
            {
                json = json.Slice(3);
            }

            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var format = root.GetProperty("format").GetInt32();
            if (format != FormatVersion)
            {
                throw new SgxInputException(path + ": manifest format " + format.ToString(System.Globalization.CultureInfo.InvariantCulture) + " is not supported (sgx reads format 1).");
            }

            var entries = new List<DeltaManifestEntry>();
            foreach (var element in root.GetProperty("entries").EnumerateArray())
            {
                entries.Add(new DeltaManifestEntry(
                    GetString(element, "context"),
                    GetString(element, "id") ?? throw new SgxInputException(path + ": a manifest entry without id."),
                    GetString(element, "idPlural"),
                    GetString(element, "base") ?? throw new SgxInputException(path + ": a manifest entry without base."),
                    element.GetProperty("translations").EnumerateArray().Select(x => x.GetString() ?? string.Empty).ToList(),
                    element.TryGetProperty("fuzzy", out var fuzzy) && fuzzy.GetBoolean()));
            }

            return new DeltaManifest(
                GetString(root, "po") ?? throw new SgxInputException(path + ": the manifest names no po."),
                GetString(root, "language"),
                GetString(root, "pluralForms"),
                root.TryGetProperty("nplurals", out var count) ? count.GetInt32() : 2,
                GetString(root, "potCreationDate"),
                entries,
                GetString(root, "id"));
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException or FormatException or DecoderFallbackException)
        {
            throw new SgxInputException(path + ": not a delta manifest: " + exception.Message, exception);
        }
    }

    /// <summary>
    /// Computes the identity of an export: a hash of the language, the Plural-Forms, the POT-Creation-Date and every exported entry's key
    /// and base hash. Two exports of an unchanged .po have the same identity; an export after any change to an exported entry (an improved
    /// suggestion, a new translation) has another, so a delta is never imported with the manifest of a later export.
    /// </summary>
    /// <param name="language">The language.</param>
    /// <param name="pluralForms">The Plural-Forms.</param>
    /// <param name="potCreationDate">The POT-Creation-Date.</param>
    /// <param name="entries">The exported entries.</param>
    /// <returns>16 lowercase hex characters.</returns>
    public static string ComputeId(string? language, string? pluralForms, string? potCreationDate, IEnumerable<DeltaManifestEntry> entries)
    {
        var builder = new StringBuilder();
        builder.Append(language).Append('\u0000').Append(pluralForms).Append('\u0000').Append(potCreationDate);
        foreach (var entry in entries)
        {
            builder.Append('\u0000').Append(entry.Context ?? "\u0001").Append('\u0004').Append(entry.Id).Append('\u0004').Append(entry.IdPlural ?? "\u0001")
                .Append('\u0004').Append(entry.Base);
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()))).Substring(0, 16);
    }

    /// <summary>
    /// Finds the entry with a key.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>The entry, or <see langword="null"/>.</returns>
    public DeltaManifestEntry? Find(PoKey key)
    {
        return this.Entries.FirstOrDefault(x => x.Key == key);
    }

    /// <summary>
    /// Writes the manifest as indented JSON with LF line ends and a final LF.
    /// </summary>
    /// <returns>The UTF-8 bytes, without a byte order mark.</returns>
    public byte[] ToBytes()
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, NewLine = "\n", Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            writer.WriteStartObject();
            writer.WriteNumber("format", FormatVersion);
            writer.WriteString("id", this.Id);
            writer.WriteString("po", this.Po);
            writer.WriteString("language", this.Language);
            writer.WriteString("pluralForms", this.PluralForms);
            writer.WriteNumber("nplurals", this.PluralCount);
            writer.WriteString("potCreationDate", this.PotCreationDate);
            writer.WriteStartArray("entries");
            foreach (var entry in this.Entries)
            {
                writer.WriteStartObject();
                writer.WriteString("context", entry.Context);
                writer.WriteString("id", entry.Id);
                writer.WriteString("idPlural", entry.IdPlural);
                writer.WriteString("base", entry.Base);
                writer.WriteStartArray("translations");
                foreach (var translation in entry.Translations)
                {
                    writer.WriteStringValue(translation);
                }

                writer.WriteEndArray();
                writer.WriteBoolean("fuzzy", entry.Fuzzy);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        stream.WriteByte((byte)'\n');
        return stream.ToArray();
    }

    private static string? GetString(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind != JsonValueKind.Null ? value.GetString() : null;
    }
}
