// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PoReader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Po;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

/// <summary>
/// Reads PO and POT files: UTF-8 with or without a byte order mark, LF or CRLF, every keyword, comment, previous field and obsolete
/// entry GNU gettext writes, and the escapes of C strings.
/// </summary>
/// <remarks>
/// Keeps what msgcat keeps, so a file read and written again is what msgmerge would write. Uses only APIs of netstandard2.1, so the
/// core can link it when it loads .po files at run time (decision 11).
/// </remarks>
internal static class PoReader
{
    private const string MsgCtxt = "msgctxt";
    private const string MsgId = "msgid";
    private const string MsgIdPlural = "msgid_plural";
    private const string MsgStr = "msgstr";

    /// <summary>
    /// Reads a file.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>The file.</returns>
    /// <exception cref="PoFormatException">The file is not a valid PO file, or not UTF-8.</exception>
    public static PoFile ReadFile(string path)
    {
        string text;
        try
        {
            text = File.ReadAllText(path, new UTF8Encoding(false, true));
        }
        catch (DecoderFallbackException exception)
        {
            throw new PoFormatException("the file is not UTF-8: " + exception.Message, 1);
        }

        return Read(text);
    }

    /// <summary>
    /// Reads the text of a file.
    /// </summary>
    /// <param name="text">The text, a leading byte order mark allowed.</param>
    /// <returns>The file.</returns>
    /// <exception cref="PoFormatException">The text is not a valid PO file, or declares a charset other than UTF-8.</exception>
    public static PoFile Read(string text)
    {
        return Read(text, false);
    }

    /// <summary>
    /// Reads the text of a file, optionally allowing one key on several active entries (a translator's delta where a msgid was edited
    /// into another entry's, which import rejects instead of refusing the whole file).
    /// </summary>
    /// <param name="text">The text, a leading byte order mark allowed.</param>
    /// <param name="allowDuplicateKeys">Whether active entries may share a key.</param>
    /// <returns>The file.</returns>
    /// <exception cref="PoFormatException">The text is not a valid PO file, or declares a charset other than UTF-8.</exception>
    public static PoFile Read(string text, bool allowDuplicateKeys)
    {
        var parser = new Parser(allowDuplicateKeys);
        var lines = text.Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            var line = lines[index];
            if (index == 0 && line.Length > 0 && line[0] == '\uFEFF')
            {
                line = line.Substring(1);
            }

            if (line.Length > 0 && line[line.Length - 1] == '\r')
            {
                line = line.Substring(0, line.Length - 1);
            }

            parser.Add(line, index + 1);
        }

        var file = parser.Finish();
        CheckCharset(file);
        return file;
    }

    /// <summary>
    /// Reads a C string literal of a PO file from its opening quote, resolving escapes.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="start">The index of the opening quote.</param>
    /// <param name="lineNumber">The line number, for errors.</param>
    /// <returns>The value.</returns>
    public static string ReadString(string line, int start, int lineNumber)
    {
        var builder = new StringBuilder();
        List<byte>? bytes = null;
        var index = start + 1;
        while (true)
        {
            if (index >= line.Length)
            {
                throw new PoFormatException("the string has no closing quote", lineNumber);
            }

            var character = line[index++];
            if (character == '"')
            {
                break;
            }

            if (character != '\\')
            {
                Flush(builder, ref bytes);
                builder.Append(character);
                continue;
            }

            if (index >= line.Length)
            {
                throw new PoFormatException("the string ends in a backslash", lineNumber);
            }

            var escape = line[index++];
            var simple = GetSimpleEscape(escape);
            if (simple != null)
            {
                Flush(builder, ref bytes);
                builder.Append(simple.Value);
                continue;
            }

            switch (escape)
            {
                case 'x':
                    var hexStart = index;
                    var hex = 0;
                    while (index < line.Length && Uri.IsHexDigit(line[index]))
                    {
                        hex = (hex * 16) + HexValue(line[index]);
                        index++;
                    }

                    if (index == hexStart)
                    {
                        throw new PoFormatException("\\x is not followed by a hexadecimal digit", lineNumber);
                    }

                    AddByte(builder, ref bytes, hex & 0xFF);
                    break;
                default:
                    if (escape < '0' || escape > '7')
                    {
                        throw new PoFormatException("invalid escape \\" + escape, lineNumber);
                    }

                    var octal = escape - '0';
                    for (var digits = 1; digits < 3 && index < line.Length && line[index] >= '0' && line[index] <= '7'; digits++)
                    {
                        octal = (octal * 8) + (line[index++] - '0');
                    }

                    AddByte(builder, ref bytes, octal & 0xFF);
                    break;
            }
        }

        for (; index < line.Length; index++)
        {
            if (line[index] != ' ' && line[index] != '\t')
            {
                throw new PoFormatException("text after the closing quote", lineNumber);
            }
        }

        Flush(builder, ref bytes);
        return builder.ToString();
    }

    private static string ReadKeyword(string rest, int lineNumber, out string value)
    {
        var end = 0;
        while (end < rest.Length && rest[end] != ' ' && rest[end] != '\t' && rest[end] != '"')
        {
            end++;
        }

        var keyword = rest.Substring(0, end);
        if (keyword != MsgCtxt && keyword != MsgId && keyword != MsgIdPlural && !keyword.StartsWith(MsgStr, StringComparison.Ordinal))
        {
            throw new PoFormatException("unknown keyword '" + keyword + "'", lineNumber);
        }

        var quote = rest.IndexOf('"', end);
        if (quote < 0 || rest.Substring(end, quote - end).Trim().Length != 0)
        {
            throw new PoFormatException(keyword + " is not followed by a string", lineNumber);
        }

        value = ReadString(rest, quote, lineNumber);
        return keyword;
    }

    private static int GetTranslationIndex(string keyword, int lineNumber)
    {
        if (keyword == MsgStr)
        {
            return 0;
        }

        if (keyword.Length > MsgStr.Length + 2
            && keyword[MsgStr.Length] == '['
            && keyword[keyword.Length - 1] == ']'
            && int.TryParse(keyword.Substring(MsgStr.Length + 1, keyword.Length - MsgStr.Length - 2), NumberStyles.None, CultureInfo.InvariantCulture, out var index))
        {
            return index;
        }

        throw new PoFormatException("unknown keyword '" + keyword + "'", lineNumber);
    }

    private static char? GetSimpleEscape(char escape)
    {
        switch (escape)
        {
            case 'a':
                return '\a';
            case 'b':
                return '\b';
            case 'f':
                return '\f';
            case 'n':
                return '\n';
            case 'r':
                return '\r';
            case 't':
                return '\t';
            case 'v':
                return '\v';
            case '\\':
            case '"':
            case '\'':
            case '?':
                return escape;
            default:
                return null;
        }
    }

    private static int HexValue(char character)
    {
        return character <= '9' ? character - '0' : (character | 0x20) - 'a' + 10;
    }

    private static void AddByte(StringBuilder builder, ref List<byte>? bytes, int value)
    {
        if (value < 0x80 && bytes is null)
        {
            builder.Append((char)value);
            return;
        }

        bytes ??= new List<byte>();
        bytes.Add((byte)value);
    }

    private static void Flush(StringBuilder builder, ref List<byte>? bytes)
    {
        if (bytes is null)
        {
            return;
        }

        builder.Append(Encoding.UTF8.GetString(bytes.ToArray()));
        bytes = null;
    }

    private static void CheckCharset(PoFile file)
    {
        var contentType = file.HeaderFields.Get("Content-Type");
        if (contentType is null)
        {
            return;
        }

        var position = contentType.IndexOf("charset=", StringComparison.OrdinalIgnoreCase);
        if (position < 0)
        {
            return;
        }

        var charset = contentType.Substring(position + 8).Trim();
        var end = charset.IndexOfAny(new[] { ';', ' ' });
        charset = end < 0 ? charset : charset.Substring(0, end);
        if (!string.Equals(charset, "UTF-8", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(charset, "UTF8", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(charset, "CHARSET", StringComparison.Ordinal)
            && !string.Equals(charset, "ASCII", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(charset, "US-ASCII", StringComparison.OrdinalIgnoreCase))
        {
            throw new PoFormatException("the charset " + charset + " is not supported; convert the file to UTF-8 (msgconv -t UTF-8)", file.Header?.Line ?? 1);
        }
    }

    /// <summary>
    /// The state of a read.
    /// </summary>
    private sealed class Parser
    {
        private readonly List<PoEntry> entries = new List<PoEntry>();
        private readonly HashSet<PoKey> activeKeys = new HashSet<PoKey>();
        private readonly bool allowDuplicateKeys;
        private Pending pending = new Pending();

        public Parser(bool allowDuplicateKeys)
        {
            this.allowDuplicateKeys = allowDuplicateKeys;
        }

        public void Add(string line, int lineNumber)
        {
            if (line.Trim().Length == 0)
            {
                if (this.pending.HasKeyword)
                {
                    this.FinishEntry();
                }

                return;
            }

            if (line.StartsWith("#~|", StringComparison.Ordinal))
            {
                this.AddPrevious(line.Substring(3), lineNumber, true);
                return;
            }

            if (line.StartsWith("#~", StringComparison.Ordinal))
            {
                this.AddKeywordOrContinuation(line.Substring(2).TrimStart(' ', '\t'), lineNumber, true);
                return;
            }

            if (line.StartsWith("#|", StringComparison.Ordinal))
            {
                this.AddPrevious(line.Substring(2), lineNumber, false);
                return;
            }

            if (line[0] == '#')
            {
                this.AddComment(line, lineNumber);
                return;
            }

            this.AddKeywordOrContinuation(line.TrimStart(' ', '\t'), lineNumber, false);
        }

        public PoFile Finish()
        {
            if (this.pending.HasKeyword)
            {
                this.FinishEntry();
            }

            PoEntry? header = null;
            var start = 0;
            if (this.entries.Count > 0 && this.entries[0].IsHeader)
            {
                header = this.entries[0];
                start = 1;
            }

            var file = new PoFile(header);
            for (var index = start; index < this.entries.Count; index++)
            {
                file.Entries.Add(this.entries[index]);
            }

            return file;
        }

        private static List<string> ReadReferences(string line, int start)
        {
            // References are separated by whitespace; since gettext 0.20 a file name with spaces is enclosed in U+2068 and U+2069
            // (written by xgettext, msgcat and msgmerge, and by sgx), which are not part of the reference.
            var references = new List<string>();
            var index = start;
            while (index < line.Length)
            {
                if (line[index] is ' ' or '\t')
                {
                    index++;
                    continue;
                }

                var builder = new StringBuilder();
                if (line[index] == PoWriter.FirstStrongIsolate)
                {
                    var end = line.IndexOf(PoWriter.PopDirectionalIsolate, index + 1);
                    if (end >= 0)
                    {
                        builder.Append(line, index + 1, end - index - 1);
                        index = end + 1;
                    }
                }

                while (index < line.Length && line[index] is not (' ' or '\t'))
                {
                    builder.Append(line[index++]);
                }

                references.Add(builder.ToString());
            }

            return references;
        }

        private static string RemoveOneSpace(string text)
        {
            return text.Length > 0 && text[0] == ' ' ? text.Substring(1) : text;
        }

        private void AddComment(string line, int lineNumber)
        {
            if (this.pending.HasKeyword)
            {
                this.FinishEntry();
            }

            this.pending.StartLine(lineNumber);
            var entry = this.pending;
            if (line.StartsWith("#.", StringComparison.Ordinal))
            {
                entry.ExtractedComments.Add(RemoveOneSpace(line.Substring(2)));
            }
            else if (line.StartsWith("#:", StringComparison.Ordinal))
            {
                entry.References.AddRange(ReadReferences(line, 2));
            }
            else if (line.StartsWith("#,", StringComparison.Ordinal))
            {
                foreach (var flag in line.Substring(2).Split(','))
                {
                    var trimmed = flag.Trim();
                    if (trimmed.Length != 0)
                    {
                        entry.Flags.Add(trimmed);
                    }
                }
            }
            else
            {
                entry.TranslatorComments.Add(RemoveOneSpace(line.Substring(1)));
            }
        }

        private void AddPrevious(string rest, int lineNumber, bool isObsolete)
        {
            if (this.pending.HasKeyword)
            {
                this.FinishEntry();
            }

            this.pending.StartLine(lineNumber);
            rest = rest.TrimStart(' ', '\t');
            if (rest.StartsWith("\"", StringComparison.Ordinal))
            {
                this.pending.AppendPrevious(ReadString(rest, 0, lineNumber), lineNumber);
                return;
            }

            var keyword = ReadKeyword(rest, lineNumber, out var value);
            switch (keyword)
            {
                case MsgCtxt:
                case MsgId:
                case MsgIdPlural:
                    this.pending.SetPrevious(keyword, value);
                    this.pending.IsObsoletePrevious |= isObsolete;
                    break;
                default:
                    throw new PoFormatException("#| holds " + keyword + "; only msgctxt, msgid and msgid_plural can be previous fields", lineNumber);
            }
        }

        private void AddKeywordOrContinuation(string rest, int lineNumber, bool isObsolete)
        {
            if (rest.StartsWith("\"", StringComparison.Ordinal))
            {
                if (this.pending.LastField is null)
                {
                    throw new PoFormatException("a string without a keyword", lineNumber);
                }

                this.pending.Append(ReadString(rest, 0, lineNumber));
                return;
            }

            var keyword = ReadKeyword(rest, lineNumber, out var value);
            if ((keyword == MsgCtxt || keyword == MsgId) && this.pending.HasTranslation)
            {
                this.FinishEntry();
            }

            this.pending.StartLine(lineNumber);
            if (isObsolete)
            {
                this.pending.IsObsolete = true;
            }

            switch (keyword)
            {
                case MsgCtxt:
                    if (this.pending.Context != null || this.pending.Id != null)
                    {
                        throw new PoFormatException("msgctxt after msgctxt or msgid", lineNumber);
                    }

                    this.pending.Context = new StringBuilder(value);
                    this.pending.LastField = this.pending.Context;
                    break;
                case MsgId:
                    if (this.pending.Id != null)
                    {
                        throw new PoFormatException("msgid after msgid", lineNumber);
                    }

                    this.pending.Id = new StringBuilder(value);
                    this.pending.LastField = this.pending.Id;
                    break;
                case MsgIdPlural:
                    if (this.pending.Id is null || this.pending.IdPlural != null)
                    {
                        throw new PoFormatException("msgid_plural without msgid", lineNumber);
                    }

                    this.pending.IdPlural = new StringBuilder(value);
                    this.pending.LastField = this.pending.IdPlural;
                    break;
                default:
                    if (this.pending.Id is null)
                    {
                        throw new PoFormatException(keyword + " without msgid", lineNumber);
                    }

                    var index = GetTranslationIndex(keyword, lineNumber);
                    if (index != this.pending.Translations.Count)
                    {
                        throw new PoFormatException(keyword + " is out of order", lineNumber);
                    }

                    if ((index > 0 || keyword.Length > MsgStr.Length) != (this.pending.IdPlural != null))
                    {
                        throw new PoFormatException(this.pending.IdPlural != null ? "a plural entry needs msgstr[n]" : "msgstr[n] needs msgid_plural", lineNumber);
                    }

                    var translation = new StringBuilder(value);
                    this.pending.Translations.Add(translation);
                    this.pending.LastField = translation;
                    break;
            }
        }

        private void FinishEntry()
        {
            var pending = this.pending;
            this.pending = new Pending();
            if (pending.Id is null)
            {
                throw new PoFormatException("an entry without msgid", pending.FirstLine);
            }

            if (pending.Translations.Count == 0)
            {
                throw new PoFormatException("an entry without msgstr", pending.FirstLine);
            }

            var entry = new PoEntry(pending.Context?.ToString(), pending.Id.ToString(), pending.IdPlural?.ToString())
            {
                IsObsolete = pending.IsObsolete,
                PreviousContext = pending.PreviousContext?.ToString(),
                PreviousId = pending.PreviousId?.ToString(),
                PreviousIdPlural = pending.PreviousIdPlural?.ToString(),
                Line = pending.FirstLine,
            };
            entry.TranslatorComments.AddRange(pending.TranslatorComments);
            entry.ExtractedComments.AddRange(pending.ExtractedComments);
            entry.References.AddRange(pending.References);
            entry.Flags.AddRange(pending.Flags);
            foreach (var translation in pending.Translations)
            {
                entry.Translations.Add(translation.ToString());
            }

            if (!entry.IsObsolete && !this.activeKeys.Add(entry.Key) && !this.allowDuplicateKeys)
            {
                throw new PoFormatException("duplicate entry " + (entry.Context is null ? string.Empty : "msgctxt \"" + entry.Context + "\" ") + "msgid \"" + entry.Id + "\"", entry.Line);
            }

            this.entries.Add(entry);
        }
    }

    /// <summary>
    /// An entry being read.
    /// </summary>
    private sealed class Pending
    {
        private StringBuilder? lastPrevious;

        public List<string> TranslatorComments { get; } = new List<string>();

        public List<string> ExtractedComments { get; } = new List<string>();

        public List<string> References { get; } = new List<string>();

        public List<string> Flags { get; } = new List<string>();

        public StringBuilder? PreviousContext { get; private set; }

        public StringBuilder? PreviousId { get; private set; }

        public StringBuilder? PreviousIdPlural { get; private set; }

        public bool IsObsoletePrevious { get; set; }

        public StringBuilder? Context { get; set; }

        public StringBuilder? Id { get; set; }

        public StringBuilder? IdPlural { get; set; }

        public List<StringBuilder> Translations { get; } = new List<StringBuilder>();

        public StringBuilder? LastField { get; set; }

        public bool IsObsolete { get; set; }

        public int FirstLine { get; private set; }

        public bool HasKeyword => this.Id != null || this.Context != null;

        public bool HasTranslation => this.Translations.Count > 0;

        public void StartLine(int lineNumber)
        {
            if (this.FirstLine == 0)
            {
                this.FirstLine = lineNumber;
            }
        }

        public void Append(string value)
        {
            this.LastField!.Append(value);
        }

        public void SetPrevious(string keyword, string value)
        {
            var builder = new StringBuilder(value);
            switch (keyword)
            {
                case MsgCtxt:
                    this.PreviousContext = builder;
                    break;
                case MsgId:
                    this.PreviousId = builder;
                    break;
                default:
                    this.PreviousIdPlural = builder;
                    break;
            }

            this.lastPrevious = builder;
        }

        public void AppendPrevious(string value, int lineNumber)
        {
            if (this.lastPrevious is null)
            {
                throw new PoFormatException("#| string without a keyword", lineNumber);
            }

            this.lastPrevious.Append(value);
        }
    }
}
