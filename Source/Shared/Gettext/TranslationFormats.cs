// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TranslationFormats.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Shared;

using System;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// The alignments and formats that translations write in their placeholders, <c>{price,12:N0}</c>. They are .NET's, but <c>msgfmt -c</c>
/// checks an entry with the flag <c>python-brace-format</c> by Python's rules, which have neither <c>N0</c> nor an alignment. So it checks a
/// copy of the .po without them and still compares the names, and what it cannot judge is checked here. Shared by the build task and sgx.
/// </summary>
internal static class TranslationFormats
{
    private static readonly char[] Braces = { '{', '}' };
    private static readonly char[] SuffixStarts = { ',', ':' };

    /// <summary>
    /// Creates the copy of a .po that <c>msgfmt -c</c> checks: every msgstr of a <c>python-brace-format</c> entry without the alignments and
    /// formats of its placeholders. Every line keeps its number. Fuzzy and obsolete entries are left as they are, as msgfmt skips them.
    /// </summary>
    /// <remarks>
    /// The file is read as bytes: gettext's syntax is ASCII, and so are the braces. In Shift_JIS, GBK, GB18030, Big5 and Johab the second
    /// byte of a character can be the one of a brace, so a file in one of them gets no copy, and msgfmt checks it as it is.
    /// </remarks>
    /// <param name="po">The .po.</param>
    /// <param name="problems">Gets the line and the text of each format that cannot be right, also in a <c>csharp-format</c> entry.</param>
    /// <returns>The copy, or <see langword="null"/> when it would be the .po itself.</returns>
    public static byte[]? RemoveFromPo(byte[] po, List<KeyValuePair<int, string>> problems)
    {
        return new PoReader(po).RemoveFormats(problems);
    }

    /// <summary>
    /// Removes the alignments and formats of the placeholders of a translation.
    /// </summary>
    /// <param name="translation">The translation.</param>
    /// <param name="problems">Gets the text of each format that cannot be right.</param>
    /// <returns>The translation without them.</returns>
    public static string Remove(string translation, List<string> problems)
    {
        var formats = new List<KeyValuePair<int, int>>();
        var found = new List<KeyValuePair<int, string>>();
        Find(translation, formats, found);
        foreach (var problem in found)
        {
            problems.Add(problem.Value);
        }

        for (var index = formats.Count - 1; index >= 0; index--)
        {
            translation = translation.Remove(formats[index].Key, formats[index].Value - formats[index].Key);
        }

        return translation;
    }

    /// <summary>
    /// Finds the alignment and format of each placeholder.
    /// </summary>
    /// <param name="text">The translation.</param>
    /// <param name="formats">Gets where each starts and ends.</param>
    /// <param name="problems">Gets the start of the placeholder and the text of each problem.</param>
    private static void Find(string text, List<KeyValuePair<int, int>> formats, List<KeyValuePair<int, string>> problems)
    {
        for (var start = text.IndexOf('{'); start >= 0 && start + 1 < text.Length; start = text.IndexOf('{', start))
        {
            if (text[start + 1] == '{')
            {
                start += 2;
                continue;
            }

            // What is malformed is left for msgfmt to report.
            var end = text.IndexOfAny(Braces, start + 1);
            if (end < 0)
            {
                return;
            }

            var nameEnd = text.IndexOfAny(SuffixStarts, start + 1, end - start - 1);
            if (text[end] == '{')
            {
                if (nameEnd > start + 1 && nameEnd == end - 1 && text[nameEnd] == ':')
                {
                    // {price:{width}} is right for Python and msgfmt, but malformed for the run time.
                    problems.Add(new KeyValuePair<int, string>(start, "the format of " + text.Substring(start, nameEnd - start) + "} is another placeholder, which only Python can use; the source text is shown instead"));
                }

                return;
            }

            if (nameEnd > start + 1)
            {
                Check(text.Substring(start, nameEnd - start) + "}", text.Substring(nameEnd, end - nameEnd), start, problems);
                formats.Add(new KeyValuePair<int, int>(nameEnd, end));
            }

            start = end;
        }
    }

    private static void Check(string placeholder, string suffix, int start, List<KeyValuePair<int, string>> problems)
    {
        var colon = suffix.IndexOf(':');
        if (suffix[0] == ',')
        {
            var alignment = (colon < 0 ? suffix.Substring(1) : suffix.Substring(1, colon - 1)).Trim(' ');
            if (!IsNumber(alignment))
            {
                problems.Add(new KeyValuePair<int, string>(start, "the width '" + alignment + "' of " + placeholder + " is not a number, so the width and the format of the source text are used"));
            }
        }

        var format = colon < 0 ? string.Empty : suffix.Substring(colon + 1);
        if (PythonFormat.LooksLikePython(format))
        {
            problems.Add(new KeyValuePair<int, string>(start, "the format '" + format + "' of " + placeholder + " looks like Python's, which .NET shows as text; write a .NET format, such as N2, or " + placeholder + " for the format of the source text"));
        }
    }

    private static bool IsNumber(string alignment)
    {
        var start = alignment.Length > 0 && alignment[0] == '-' ? 1 : 0;
        for (var index = start; index < alignment.Length; index++)
        {
            if (alignment[index] < '0' || alignment[index] > '9')
            {
                return false;
            }
        }

        return alignment.Length > start;
    }

    /// <summary>
    /// Reads the bytes of a .po as gettext does: comments, keywords and strings. It never fails; msgfmt reports a syntax error.
    /// </summary>
    private sealed class PoReader
    {
        private static readonly string[] CharsetsWithBraceBytes =
        {
            "SHIFT", "SJIS", "CSSHIFTJIS", "CP932", "MS932", "WINDOWS-932", "WINDOWS-31J", "GBK", "GB18030", "CP936", "MS936", "WINDOWS-936", "BIG5", "BIG-5", "CP950", "MS950", "WINDOWS-950", "JOHAB", "CP1361",
        };

        // gettext ends a flag at each of them.
        private static readonly char[] FlagSeparators = { ',', ' ', '\t', '\r', '\f', '\v' };

        private readonly byte[] po;

        // The current msgstr: its characters, one per byte, and where each starts, ends and is.
        private readonly StringBuilder text = new StringBuilder();
        private readonly List<int> starts = new List<int>();
        private readonly List<int> ends = new List<int>();
        private readonly List<int> lines = new List<int>();

        private readonly List<KeyValuePair<int, int>> removed = new List<KeyValuePair<int, int>>();
        private readonly List<KeyValuePair<int, string>> problems = new List<KeyValuePair<int, string>>();
        private int position;
        private int line = 1;
        private Part part;
        private bool hasId;
        private bool hasTranslation;
        private bool isFuzzy;
        private bool isPythonBrace;
        private bool isCSharp;
        private bool hasBraceBytes;

        public PoReader(byte[] po)
        {
            this.po = po;
        }

        private enum Part
        {
            None,
            Id,
            Translation,
        }

        public byte[]? RemoveFormats(List<KeyValuePair<int, string>> foundProblems)
        {
            while (this.position < this.po.Length && !this.hasBraceBytes)
            {
                this.ReadToken();
            }

            this.FinishTranslation();
            if (this.hasBraceBytes)
            {
                return null;
            }

            foundProblems.AddRange(this.problems);
            return this.removed.Count == 0 ? null : this.CreateCopy();
        }

        private static bool IsKeywordCharacter(byte value)
        {
            return (value >= 'a' && value <= 'z') || value == '_';
        }

        private static string Decode(string bytes)
        {
            // A name or a format may hold characters of the .po's charset, which is nearly always UTF-8.
            var buffer = new byte[bytes.Length];
            for (var index = 0; index < buffer.Length; index++)
            {
                buffer[index] = (byte)bytes[index];
            }

            try
            {
                return new UTF8Encoding(false, true).GetString(buffer);
            }
            catch (DecoderFallbackException)
            {
                return bytes;
            }
        }

        private void ReadToken()
        {
            var value = this.po[this.position];
            if (value == '#')
            {
                this.ReadComment();
            }
            else if (value == '"')
            {
                this.ReadString();
            }
            else if (IsKeywordCharacter(value))
            {
                this.ReadKeyword();
            }
            else
            {
                // Whitespace, and the [0] of msgstr[0].
                this.line += value == '\n' ? 1 : 0;
                this.position++;
            }
        }

        private void ReadComment()
        {
            this.StartEntry();
            var end = Array.IndexOf(this.po, (byte)'\n', this.position);
            end = end < 0 ? this.po.Length : end;
            var kind = this.position + 1 < end ? (char)this.po[this.position + 1] : ' ';
            if (kind == '~')
            {
                // An obsolete entry is a comment, and the flags before it are its own.
                this.ClearFlags();
            }
            else if (kind == ',' || kind == '=')
            {
                foreach (var flag in Encoding.ASCII.GetString(this.po, this.position + 2, end - this.position - 2).Split(FlagSeparators))
                {
                    var name = flag.StartsWith("possible-", StringComparison.Ordinal) ? flag.Substring("possible-".Length) : flag;
                    this.isFuzzy |= name == "fuzzy";
                    this.isPythonBrace |= name == "python-brace-format";
                    this.isCSharp |= name == "csharp-format";
                }
            }

            this.position = end;
        }

        private void ReadKeyword()
        {
            var start = this.position;
            while (this.position < this.po.Length && IsKeywordCharacter(this.po[this.position]))
            {
                this.position++;
            }

            switch (Encoding.ASCII.GetString(this.po, start, this.position - start))
            {
                case "msgid":
                    this.StartEntry();
                    this.part = Part.Id;
                    break;
                case "msgstr":
                    this.FinishTranslation();
                    this.part = Part.Translation;
                    this.hasTranslation = true;
                    break;
                case "msgid_plural":
                    this.part = Part.None;
                    break;
                default:
                    this.StartEntry();
                    this.part = Part.None;
                    this.hasId = true;
                    break;
            }
        }

        private void ReadString()
        {
            this.position++;
            var isRead = this.part == Part.Translation && (!this.hasId || (!this.isFuzzy && (this.isPythonBrace || this.isCSharp)));
            while (this.position < this.po.Length && this.po[this.position] != '"' && this.po[this.position] != '\n')
            {
                var start = this.position;
                var value = this.ReadCharacter();
                this.hasId |= this.part == Part.Id;
                if (isRead)
                {
                    this.text.Append(value);
                    this.starts.Add(start);
                    this.ends.Add(this.position);
                    this.lines.Add(this.line);
                }
            }

            if (this.position < this.po.Length && this.po[this.position] == '"')
            {
                this.position++;
            }
        }

        private char ReadCharacter()
        {
            var value = (char)this.po[this.position++];
            if (value != '\\' || this.position == this.po.Length || this.po[this.position] == '\n')
            {
                return value;
            }

            value = (char)this.po[this.position++];
            switch (value)
            {
                case 'n':
                    return '\n';
                case 't':
                    return '\t';
                case 'b':
                    return '\b';
                case 'r':
                    return '\r';
                case 'f':
                    return '\f';
                case 'v':
                    return '\v';
                case 'a':
                    return '\a';
                case 'x':
                    return this.ReadCode(0, 16, int.MaxValue);
                default:
                    return value >= '0' && value <= '7' ? this.ReadCode(value - '0', 8, 2) : value;
            }
        }

        private char ReadCode(int code, int radix, int maximumLength)
        {
            for (; maximumLength > 0 && this.position < this.po.Length; maximumLength--, this.position++)
            {
                var value = (char)this.po[this.position];
                var digit = value >= '0' && value <= '9' ? value - '0' : value >= 'a' && value <= 'f' ? value - 'a' + 10 : value >= 'A' && value <= 'F' ? value - 'A' + 10 : radix;
                if (digit >= radix)
                {
                    break;
                }

                code = ((code * radix) + digit) & 0xFF;
            }

            return (char)code;
        }

        /// <summary>
        /// A comment or a keyword after a msgstr starts the next entry.
        /// </summary>
        private void StartEntry()
        {
            if (!this.hasTranslation)
            {
                return;
            }

            this.FinishTranslation();
            this.part = Part.None;
            this.hasTranslation = false;
            this.hasId = false;
            this.ClearFlags();
        }

        private void ClearFlags()
        {
            this.isFuzzy = false;
            this.isPythonBrace = false;
            this.isCSharp = false;
        }

        private void FinishTranslation()
        {
            if (this.text.Length == 0)
            {
                return;
            }

            var translation = this.text.ToString();
            if (!this.hasId)
            {
                this.ReadCharset(translation);
            }
            else
            {
                var formats = new List<KeyValuePair<int, int>>();
                var found = new List<KeyValuePair<int, string>>();
                Find(translation, formats, found);
                foreach (var problem in found)
                {
                    this.problems.Add(new KeyValuePair<int, string>(this.lines[problem.Key], Decode(problem.Value)));
                }

                foreach (var format in this.isPythonBrace ? formats : new List<KeyValuePair<int, int>>())
                {
                    for (var index = format.Key; index < format.Value; index++)
                    {
                        this.removed.Add(new KeyValuePair<int, int>(this.starts[index], this.ends[index]));
                    }
                }
            }

            this.text.Clear();
            this.starts.Clear();
            this.ends.Clear();
            this.lines.Clear();
        }

        private void ReadCharset(string header)
        {
            const string Start = "charset=";
            var start = header.IndexOf(Start, StringComparison.OrdinalIgnoreCase);
            var charset = start < 0 ? string.Empty : header.Substring(start + Start.Length).TrimStart(' ', '"');
            foreach (var name in CharsetsWithBraceBytes)
            {
                this.hasBraceBytes |= charset.StartsWith(name, StringComparison.OrdinalIgnoreCase);
            }
        }

        private byte[] CreateCopy()
        {
            var copy = new List<byte>(this.po.Length);
            var start = 0;
            foreach (var range in this.removed)
            {
                copy.AddRange(new ArraySegment<byte>(this.po, start, range.Key - start));
                start = range.Value;
            }

            copy.AddRange(new ArraySegment<byte>(this.po, start, this.po.Length - start));
            return copy.ToArray();
        }
    }
}
