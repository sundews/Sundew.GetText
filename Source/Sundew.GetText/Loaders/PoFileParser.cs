// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PoFileParser.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Loaders;

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

/// <summary>
/// Parses PO files into what GNU gettext's msgfmt would compile them to, following its grammar rather than the lines of the file.
/// See https://www.gnu.org/software/gettext/manual/html_node/PO-Files.html.
/// </summary>
/// <remarks>
/// <para>
/// Fuzzy entries, obsolete entries and entries whose (first) translation is empty are left out; the header entry is kept even when it is
/// fuzzy. As msgfmt converts a file to UTF-8, the charset of the header reads UTF-8 whatever the file uses, and as msgfmt does, its
/// POT-Creation-Date is left out.
/// </para>
/// <para>
/// Works on bytes, because an escape such as \303 stands for a byte in the file's charset. What msgfmt refuses without -c is an error here too:
/// also a line break at the start or end of only some texts of an entry, and text that is not ASCII without a charset in the header. The
/// checks of msgfmt -c, such as those of the placeholders, are not made. A charset may also have a name that only .NET knows.
/// </para>
/// </remarks>
internal sealed class PoFileParser
{
    private const string CharsetField = "charset=";
    private const string CharsetPlaceholder = "CHARSET";
    private const string Utf8Charset = "UTF-8";
    private const string CreationDateField = "POT-Creation-Date:";
    private const byte ContextSeparator = 4;
    private static readonly char[] CharsetEnd = { ' ', '\t', '\n' };
    private readonly byte[] bytes;
    private readonly string? name;
    private readonly Encoding encoding;
    private readonly Encoding? strictEncoding;
    private readonly HashSet<int>? invalidLines;
    private readonly List<(int Start, int Length)> translations = new List<(int Start, int Length)>();
    private int position;
    private int line = 1;
    private bool isObsoleteLine;
    private bool isPreviousLine;

    // The current token.
    private Token token;
    private int tokenLine;
    private int number;
    private bool isTokenObsolete;
    private bool isTokenPrevious;
    private bool isTokenFuzzy;
    private byte[] literal = new byte[256];
    private int literalLength;

    // The current entry; its texts are in the file's charset.
    private byte[] text = new byte[1024];
    private int textLength;
    private bool isObsolete;
    private bool isCheckingBytes;

    /// <summary>
    /// Initializes a new instance of the <see cref="PoFileParser"/> class.
    /// </summary>
    /// <param name="bytes">The bytes of the file, converted to UTF-8 if <paramref name="invalidLines"/> is given.</param>
    /// <param name="name">The name of the file for error messages, or <see langword="null"/>.</param>
    /// <param name="encoding">The encoding of the file, or <see langword="null"/> when it is not known, so that only ASCII is expected.</param>
    /// <param name="invalidLines">The lines that were not valid in the encoding, when the bytes were converted.</param>
    private PoFileParser(byte[] bytes, string? name, Encoding? encoding, HashSet<int>? invalidLines)
    {
        this.bytes = bytes;
        this.name = name;
        this.encoding = encoding ?? Encoding.UTF8;
        this.strictEncoding = encoding is null ? null : GetStrict(encoding);
        this.invalidLines = invalidLines;
    }

    private enum Token
    {
        End,
        Comment,
        Domain,
        Context,
        Id,
        PluralId,
        Translation,
        String,
        Number,
        OpenBracket,
        CloseBracket,
    }

    /// <summary>
    /// Parses a PO file.
    /// </summary>
    /// <param name="bytes">The bytes of the file.</param>
    /// <param name="name">The name of the file for error messages, or <see langword="null"/>.</param>
    /// <returns>The content.</returns>
    /// <exception cref="CatalogLoadingException">The file is malformed or its charset is not supported.</exception>
    public static ParsedCatalog Parse(byte[] bytes, string? name)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            throw CreateException(name, 1, "the file starts with a byte order mark, which GNU gettext does not read; save it as UTF-8 without one", null);
        }

        var encoding = new PoFileParser(bytes, name, null, null).FindEncoding();
        HashSet<int>? invalidLines = null;
        if (encoding is { IsSingleByte: false } && !IsUtf8(encoding))
        {
            // In an encoding such as Shift_JIS a byte of a character may look like a quote or a backslash.
            invalidLines = new HashSet<int>();
            bytes = ConvertToUtf8(bytes, encoding, invalidLines);
        }

        return new PoFileParser(bytes, name, encoding, invalidLines).ParseEntries();
    }

    private static bool IsUtf8(Encoding encoding)
    {
        return encoding.CodePage == Encoding.UTF8.CodePage;
    }

    private static Encoding GetStrict(Encoding encoding)
    {
        var strictEncoding = (Encoding)encoding.Clone();
        strictEncoding.DecoderFallback = DecoderFallback.ExceptionFallback;
        return strictEncoding;
    }

    /// <summary>
    /// Decodes bytes that all belong to characters of the encoding.
    /// </summary>
    /// <returns>The text, or <see langword="null"/> when some do not.</returns>
    private static string? TryDecode(byte[] bytes, int start, int length, Encoding strictEncoding)
    {
        string text;
        try
        {
            text = strictEncoding.GetString(bytes, start, length);
        }
        catch (DecoderFallbackException)
        {
            return null;
        }

        // .NET gives a byte that a code page does not assign a control or private use character instead of an exception. The control
        // characters are assigned in the ISO 8859 charsets, and the private use ones that have two bytes in the East Asian ones.
        var hasControls = strictEncoding.CodePage is >= 28591 and <= 28605;
        for (var i = 0; i < text.Length; i++)
        {
            if (((!hasControls && text[i] is >= '\u0080' and <= '\u009F') || text[i] is >= '\uE000' and <= '\uF8FF') && strictEncoding.GetByteCount(text.Substring(i, 1)) == 1)
            {
                return null;
            }
        }

        return text;
    }

    /// <summary>
    /// Converts a file line by line, as a line that is not valid is an error only if it is not a comment.
    /// </summary>
    private static byte[] ConvertToUtf8(byte[] bytes, Encoding encoding, HashSet<int> invalidLines)
    {
        var strictEncoding = GetStrict(encoding);
        using var converted = new MemoryStream(bytes.Length * 2);
        var line = 1;
        for (var start = 0; start < bytes.Length; line++)
        {
            var end = Array.IndexOf(bytes, (byte)'\n', start);
            var length = (end < 0 ? bytes.Length : end + 1) - start;
            var text = TryDecode(bytes, start, length, strictEncoding);
            if (text is null)
            {
                invalidLines.Add(line);

                // Without the line end, which a character that is cut off would take with it.
                text = end < 0 ? encoding.GetString(bytes, start, length) : encoding.GetString(bytes, start, length - 1) + "\n";
            }

            var utf8 = Encoding.UTF8.GetBytes(text);
            converted.Write(utf8, 0, utf8.Length);
            start += length;
        }

        return converted.ToArray();
    }

    private static CatalogLoadingException CreateException(string? name, int line, string message, Exception? innerException)
    {
        return new CatalogLoadingException(name is null ? $"Line {line} of the PO file: {message}." : $"{name}({line}): {message}.", line, innerException);
    }

    private static bool IsKeywordStart(int character)
    {
        return character is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or '_' or '$';
    }

    private static bool IsDigit(int character)
    {
        return character is >= '0' and <= '9';
    }

    private static int GetHexadecimalValue(int character)
    {
        return character switch
        {
            >= '0' and <= '9' => character - '0',
            >= 'a' and <= 'f' => character - 'a' + 10,
            >= 'A' and <= 'F' => character - 'A' + 10,
            _ => -1,
        };
    }

    private static void Append(ref byte[] buffer, ref int length, byte[] source, int start, int count)
    {
        if (count > buffer.Length - length)
        {
            Array.Resize(ref buffer, Math.Max(buffer.Length * 2, length + count));
        }

        Buffer.BlockCopy(source, start, buffer, length, count);
        length += count;
    }

    private static bool IsAscii(byte[] bytes, int start, int length)
    {
        for (var i = start; i < start + length; i++)
        {
            if (bytes[i] >= 0x80)
            {
                return false;
            }
        }

        return true;
    }

    private static bool TryFindCharset(string header, out int start, out int length)
    {
        start = header.IndexOf(CharsetField, StringComparison.Ordinal);
        length = 0;
        if (start < 0)
        {
            return false;
        }

        start += CharsetField.Length;
        var end = header.IndexOfAny(CharsetEnd, start);
        length = (end < 0 ? header.Length : end) - start;
        return length > 0;
    }

    /// <summary>
    /// Gets the header as msgfmt writes it.
    /// </summary>
    private static string GetCompiledHeader(string header)
    {
        if (TryFindCharset(header, out var start, out var length))
        {
            header = header.Substring(0, start) + Utf8Charset + header.Substring(start + length);
        }

        // The line end in front finds the field at the start of a line only.
        var lines = "\n" + header;
        var fieldStart = lines.IndexOf("\n" + CreationDateField, StringComparison.Ordinal);
        if (fieldStart < 0)
        {
            return header;
        }

        var fieldEnd = header.IndexOf('\n', fieldStart);
        return fieldEnd < 0 ? header.Substring(0, fieldStart) : header.Remove(fieldStart, fieldEnd + 1 - fieldStart);
    }

    /// <summary>
    /// Reads up to the header entry, which is the first one but for unusual files, and gets the encoding it names, or <see langword="null"/>
    /// when it names none, as with the CHARSET of a header that was never filled in.
    /// </summary>
    private Encoding? FindEncoding()
    {
        this.ReadToken();
        while (this.ReadEntry(out var entry))
        {
            if (!entry.IsHeader || this.isObsolete)
            {
                continue;
            }

            var header = this.Decode(this.translations[0]);
            if (!TryFindCharset(header, out var start, out var length))
            {
                return null;
            }

            var charset = header.Substring(start, length);
            try
            {
                return string.Equals(charset, CharsetPlaceholder, StringComparison.Ordinal) ? null : CatalogEncoding.Get(charset);
            }
            catch (CatalogLoadingException exception)
            {
                throw CreateException(this.name, entry.Line, exception.Message, exception);
            }
        }

        return null;
    }

    private ParsedCatalog ParseEntries()
    {
        var catalog = new ParsedCatalog();
        var lines = new Dictionary<string, int>(StringComparer.Ordinal);
        this.ReadToken();
        while (this.ReadEntry(out var entry))
        {
            var key = this.Decode(entry.Id);
            if (entry.HasContext)
            {
                key = this.Decode(entry.Context) + Catalog.CONTEXTGLUE + key;
            }

            if (lines.TryGetValue(key, out var firstLine))
            {
                throw CreateException(this.name, entry.Line, $"the entry has the same msgid as the one at line {firstLine}", null);
            }

            lines.Add(key, entry.Line);
            if (this.isObsolete || (entry.IsFuzzy && !entry.IsHeader) || this.translations[0].Length == 0)
            {
                continue;
            }

            this.CheckBytes(entry);
            this.CheckLineBreaks(entry);
            var translated = new string[this.translations.Count];
            for (var i = 0; i < translated.Length; i++)
            {
                translated[i] = this.Decode(this.translations[i]);
            }

            if (entry.IsHeader)
            {
                translated[0] = GetCompiledHeader(translated[0]);
                catalog.AddHeaders(translated[0]);
            }

            catalog.Translations.Add(key, translated);
        }

        return catalog;
    }

    /// <summary>
    /// Reads the next entry; its texts are ranges of <see cref="text"/> and its translations are in <see cref="translations"/>.
    /// </summary>
    private bool ReadEntry(out Entry entry)
    {
        entry = default;
        this.isCheckingBytes = this.strictEncoding != null;
        this.textLength = 0;
        this.translations.Clear();
        while (this.token == Token.Comment)
        {
            entry.IsFuzzy |= this.isTokenFuzzy;
            this.ReadToken();
        }

        if (this.token == Token.End)
        {
            return false;
        }

        if (this.token == Token.Domain)
        {
            throw this.CreateException("a domain directive is not supported; a .po file holds the texts of one domain");
        }

        this.isObsolete = this.isTokenObsolete;
        if (this.isTokenPrevious)
        {
            this.ReadPreviousTexts();
        }

        entry.Line = this.tokenLine;
        entry.HasContext = this.token == Token.Context;
        if (entry.HasContext)
        {
            entry.Context = this.ReadTexts("msgctxt", false);
        }

        this.Expect(Token.Id, "msgid", false);
        entry.Line = this.tokenLine;
        entry.Id = this.ReadTexts("msgid", false);
        entry.IsHeader = !entry.HasContext && entry.Id.Length == 0;

        // As for msgfmt, a name in the header, such as that of the translator, does not make a UTF-8 file unreadable.
        this.isCheckingBytes &= !entry.IsHeader || !IsUtf8(this.encoding);

        entry.IsPlural = this.token == Token.PluralId && !this.isTokenPrevious;
        if (entry.IsPlural)
        {
            entry.PluralId = this.ReadTexts("msgid_plural", false);
        }

        if (this.token != Token.Translation)
        {
            // The token may be that of the next entry, some lines further down.
            throw CreateException(this.name, entry.Line, "the entry has no msgstr directly after its " + (entry.IsPlural ? "msgid_plural" : "msgid"), null);
        }

        this.Expect(Token.Translation, "msgstr", false);
        entry.TranslationLine = this.tokenLine;
        if (!entry.IsPlural)
        {
            this.translations.Add(this.ReadTexts("msgstr", false));
            return true;
        }

        while (this.token == Token.Translation)
        {
            this.ReadEntryToken();
            this.Expect(Token.OpenBracket, "[ after the msgstr of a plural", false);
            this.ReadEntryToken();
            this.Expect(Token.Number, "a number after msgstr[", false);
            if (this.number != this.translations.Count)
            {
                throw this.CreateException($"msgstr[{this.translations.Count}] was expected");
            }

            this.ReadEntryToken();
            this.Expect(Token.CloseBracket, "] after the number of the msgstr", false);
            this.translations.Add(this.ReadTexts("msgstr[]", false));
        }

        return true;
    }

    private void ReadPreviousTexts()
    {
        if (this.token == Token.Context)
        {
            this.ReadTexts("#| msgctxt", true);
        }

        this.Expect(Token.Id, "#| msgid", true);
        this.ReadTexts("#| msgid", true);
        if (this.token == Token.PluralId && this.isTokenPrevious)
        {
            this.ReadTexts("#| msgid_plural", true);
        }
    }

    /// <summary>
    /// Reads the strings that follow the current token, at least one, and joins them.
    /// </summary>
    private (int Start, int Length) ReadTexts(string keyword, bool isPrevious)
    {
        this.ReadEntryToken();
        this.Expect(Token.String, "a string after " + keyword, isPrevious);
        var start = this.textLength;
        while (this.token == Token.String && this.isTokenPrevious == isPrevious)
        {
            Append(ref this.text, ref this.textLength, this.literal, 0, this.literalLength);
            this.ReadEntryToken();
        }

        return (start, this.textLength - start);
    }

    /// <summary>
    /// Checks the bytes of an entry that is kept; escapes can give any byte. An invalid one stays in a UTF-8 file, as msgfmt does not convert it.
    /// </summary>
    private void CheckBytes(in Entry entry)
    {
        if (this.strictEncoding is null)
        {
            if (!IsAscii(this.text, 0, this.textLength))
            {
                throw CreateException(this.name, entry.Line, "the entry has text that is not ASCII, but the header of the file does not name its charset, as \"Content-Type: text/plain; charset=UTF-8\\n\" does", null);
            }

            return;
        }

        if (IsUtf8(this.encoding) || IsAscii(this.text, 0, this.textLength))
        {
            return;
        }

        this.CheckBytes(entry.Context, entry.Line);
        this.CheckBytes(entry.Id, entry.Line);
        this.CheckBytes(entry.PluralId, entry.Line);
        foreach (var translation in this.translations)
        {
            this.CheckBytes(translation, entry.TranslationLine);
        }
    }

    private void CheckBytes((int Start, int Length) range, int textLine)
    {
        if (TryDecode(this.text, range.Start, range.Length, this.strictEncoding!) is null)
        {
            throw this.CreateInvalidBytesException(textLine);
        }
    }

    /// <summary>
    /// Checks that either all texts of an entry start with a line break or none, and the same for their ends, as msgfmt does even without -c.
    /// </summary>
    private void CheckLineBreaks(in Entry entry)
    {
        if (entry.Id.Length == 0)
        {
            return;
        }

        if (entry.IsPlural)
        {
            this.CheckLineBreaks(entry, entry.PluralId, "msgid_plural");
        }

        for (var i = 0; i < this.translations.Count; i++)
        {
            this.CheckLineBreaks(entry, this.translations[i], entry.IsPlural ? "msgstr[" + i + "]" : "msgstr");
        }
    }

    private void CheckLineBreaks(in Entry entry, (int Start, int Length) range, string keyword)
    {
        const byte lineBreak = (byte)'\n';
        var isAtStart = range.Length > 0 && this.text[range.Start] == lineBreak;
        var isAtEnd = range.Length > 0 && this.text[range.Start + range.Length - 1] == lineBreak;
        var isIdAtStart = this.text[entry.Id.Start] == lineBreak;
        if (isAtStart != isIdAtStart || isAtEnd != (this.text[entry.Id.Start + entry.Id.Length - 1] == lineBreak))
        {
            throw CreateException(this.name, entry.TranslationLine, $"the msgid and the {keyword} do not both {(isAtStart != isIdAtStart ? "start" : "end")} with a line break (\\n)", null);
        }
    }

    private void Expect(Token expected, string description, bool isPrevious)
    {
        if (this.token != expected || this.isTokenPrevious != isPrevious)
        {
            throw this.CreateException(description + " was expected");
        }

        if (this.isTokenObsolete != this.isObsolete)
        {
            throw this.CreateException("some lines of the entry start with #~ and others do not");
        }
    }

    /// <summary>
    /// Reads the token after one of an entry; a string that continues the entry must be as obsolete as it.
    /// </summary>
    private void ReadEntryToken()
    {
        this.ReadToken();
        if (this.token == Token.String && this.isTokenObsolete != this.isObsolete)
        {
            throw this.CreateException("some lines of the entry start with #~ and others do not");
        }
    }

    private void ReadToken()
    {
        while (true)
        {
            var character = this.Peek();
            this.tokenLine = this.line;
            this.isTokenObsolete = this.isObsoleteLine;
            this.isTokenPrevious = this.isPreviousLine;
            switch (character)
            {
                case -1:
                    this.token = Token.End;
                    this.isTokenPrevious = false;
                    return;
                case '\n':
                    this.position++;
                    this.line++;
                    this.isObsoleteLine = false;
                    this.isPreviousLine = false;
                    continue;
                case ' ':
                case '\t':
                case '\r':
                case '\f':
                case '\v':
                    this.position++;
                    continue;
                case '#':
                    this.position++;
                    if (this.ReadComment())
                    {
                        return;
                    }

                    continue;
                case '"':
                    this.position++;
                    this.ReadString();
                    this.token = Token.String;
                    return;
                case '[':
                case ']':
                    this.position++;
                    this.token = character == '[' ? Token.OpenBracket : Token.CloseBracket;
                    return;
                default:
                    if (IsDigit(character))
                    {
                        this.ReadNumber();
                        return;
                    }

                    if (IsKeywordStart(character))
                    {
                        this.ReadKeyword();
                        return;
                    }

                    throw this.CreateException("unexpected " + (character is > ' ' and < 0x7F ? "'" + (char)character + "'" : "character"));
            }
        }
    }

    /// <summary>
    /// Gets the next byte, or -1 at the end, skipping backslashes that continue a line.
    /// </summary>
    private int Peek()
    {
        while (this.SkipContinuation())
        {
        }

        return this.position < this.bytes.Length ? this.bytes[this.position] : -1;
    }

    private bool SkipContinuation()
    {
        var next = this.position + 1;
        if (next >= this.bytes.Length || this.bytes[this.position] != '\\')
        {
            return false;
        }

        if (this.bytes[next] == '\r')
        {
            next++;
        }

        if (next >= this.bytes.Length || this.bytes[next] != '\n')
        {
            return false;
        }

        this.position = next + 1;
        this.line++;
        return true;
    }

    /// <summary>
    /// Reads what follows a '#': a comment, or the start of a line that belongs to an obsolete entry (#~) or holds a previous text (#|).
    /// </summary>
    /// <returns><see langword="true"/> for a comment, which is the current token then.</returns>
    private bool ReadComment()
    {
        var kind = this.Peek();
        if (kind is '~' or '|')
        {
            this.position++;
            this.isObsoleteLine |= kind == '~';
            this.isPreviousLine |= kind == '|';
            if (kind == '~' && this.Peek() == '|')
            {
                this.position++;
                this.isPreviousLine = true;
            }

            return false;
        }

        this.token = Token.Comment;
        this.isTokenFuzzy = false;

        // Flags are words between commas or spaces; matched counts the characters of the current one that spell fuzzy, or is -1.
        const string fuzzy = "fuzzy";
        var isFlags = kind is ',' or '=' or '!';
        var matched = 0;
        if (isFlags)
        {
            this.position++;
        }

        while (true)
        {
            var character = this.Peek();
            var isEnd = character is -1 or '\n';
            if (isEnd || character is ',' or ' ' or '\t' or '\r' or '\f' or '\v')
            {
                this.isTokenFuzzy |= isFlags && matched == fuzzy.Length;
                matched = 0;
            }
            else
            {
                matched = matched >= 0 && matched < fuzzy.Length && character == fuzzy[matched] ? matched + 1 : -1;
            }

            if (isEnd)
            {
                return true;
            }

            this.position++;
        }
    }

    private void ReadNumber()
    {
        this.token = Token.Number;
        this.number = 0;
        for (var character = this.Peek(); IsDigit(character); character = this.Peek())
        {
            // Large enough to be out of order, without overflowing.
            this.number = Math.Min((this.number * 10) + (character - '0'), 1_000_000);
            this.position++;
        }
    }

    private void ReadKeyword()
    {
        this.literalLength = 0;
        for (var character = this.Peek(); IsKeywordStart(character) || IsDigit(character); character = this.Peek())
        {
            Append(ref this.literal, ref this.literalLength, this.bytes, this.position, 1);
            this.position++;
        }

        var keyword = Encoding.ASCII.GetString(this.literal, 0, this.literalLength);
        this.token = keyword switch
        {
            "msgid" => Token.Id,
            "msgstr" => Token.Translation,
            "msgctxt" => Token.Context,
            "msgid_plural" => Token.PluralId,
            "domain" => Token.Domain,
            _ => throw this.CreateException($"unknown keyword '{keyword}'"),
        };
    }

    /// <summary>
    /// Reads a string after its opening quote into <see cref="literal"/>.
    /// </summary>
    private void ReadString()
    {
        this.literalLength = 0;
        var isTerminated = false;
        var start = this.position;
        while (true)
        {
            var character = this.position < this.bytes.Length ? this.bytes[this.position] : -1;
            if (character is -1 or '\n')
            {
                throw this.CreateException("the string has no closing quote");
            }

            if (character is not ('"' or '\\' or 0 or ContextSeparator))
            {
                this.position++;
                continue;
            }

            this.ReadCharacters(start, this.position - start, !isTerminated);

            if (character == '"')
            {
                this.position++;
                return;
            }

            if (character == '\\' && this.SkipContinuation())
            {
                start = this.position;
                continue;
            }

            this.position++;
            var value = character == '\\' ? this.ReadEscape() : (byte)character;

            // msgfmt keeps a string as a C string, so it ends at the first null character.
            isTerminated |= value == 0;
            if (!isTerminated)
            {
                if (value == ContextSeparator)
                {
                    throw this.CreateException("the string holds the character \\004, which separates a context from its msgid in a catalog");
                }

                if (this.literalLength == this.literal.Length)
                {
                    Array.Resize(ref this.literal, this.literal.Length * 2);
                }

                this.literal[this.literalLength++] = value;
            }

            start = this.position;
        }
    }

    /// <summary>
    /// Reads an escape after its backslash. These are the ones GNU gettext knows; \' and \? are not among them.
    /// </summary>
    private byte ReadEscape()
    {
        var character = this.Peek();
        if (character is >= '0' and <= '7')
        {
            var octal = 0;
            for (var digits = 0; digits < 3 && character is >= '0' and <= '7'; digits++)
            {
                octal = (octal * 8) + (character - '0');
                this.position++;
                character = this.Peek();
            }

            return (byte)octal;
        }

        this.position++;
        switch (character)
        {
            case 'n':
                return (byte)'\n';
            case 't':
                return (byte)'\t';
            case 'r':
                return (byte)'\r';
            case 'a':
                return (byte)'\a';
            case 'b':
                return (byte)'\b';
            case 'f':
                return (byte)'\f';
            case 'v':
                return (byte)'\v';
            case '\\':
            case '"':
                return (byte)character;
            case 'x' when GetHexadecimalValue(this.Peek()) >= 0:
                var hexadecimal = 0;
                for (var digit = GetHexadecimalValue(this.Peek()); digit >= 0; digit = GetHexadecimalValue(this.Peek()))
                {
                    hexadecimal = ((hexadecimal * 16) + digit) & 0xFF;
                    this.position++;
                }

                return (byte)hexadecimal;
            default:
                throw this.CreateException("the string holds an escape that GNU gettext does not know");
        }
    }

    /// <summary>
    /// Checks characters of a string that are written as they are and adds them to <see cref="literal"/> in the file's charset.
    /// </summary>
    private void ReadCharacters(int start, int length, bool isAdded)
    {
        var source = this.bytes;
        if (!IsAscii(source, start, length))
        {
            if (this.invalidLines is null ? this.isCheckingBytes && TryDecode(source, start, length, this.strictEncoding!) is null : this.invalidLines.Contains(this.line))
            {
                throw this.CreateInvalidBytesException(this.line);
            }

            if (this.invalidLines != null)
            {
                // Back from UTF-8, because an escape next to them may give the other byte of a character.
                source = this.encoding.GetBytes(Encoding.UTF8.GetString(source, start, length));
                start = 0;
                length = source.Length;
            }
        }

        if (isAdded)
        {
            Append(ref this.literal, ref this.literalLength, source, start, length);
        }
    }

    private string Decode((int Start, int Length) range)
    {
        return this.encoding.GetString(this.text, range.Start, range.Length);
    }

    private CatalogLoadingException CreateInvalidBytesException(int invalidLine)
    {
        return CreateException(this.name, invalidLine, $"the string is not valid {this.encoding.WebName}, the charset of the file", null);
    }

    private CatalogLoadingException CreateException(string message)
    {
        return CreateException(this.name, this.tokenLine, message, null);
    }

    /// <summary>
    /// An entry; its texts are ranges of <see cref="text"/>.
    /// </summary>
    private struct Entry
    {
        public int Line;
        public int TranslationLine;
        public bool HasContext;
        public bool IsHeader;
        public bool IsFuzzy;
        public bool IsPlural;
        public (int Start, int Length) Context;
        public (int Start, int Length) Id;
        public (int Start, int Length) PluralId;
    }
}
