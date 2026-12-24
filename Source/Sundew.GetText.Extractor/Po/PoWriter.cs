// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PoWriter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Po;

using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>
/// Writes PO and POT files byte for byte as msgmerge and msgcat of GNU gettext 1.0 write them by default: LF, lines of at most 79
/// columns, the same line breaks, escapes and comment order, and the same normalization of flags and previous fields.
/// </summary>
/// <remarks>
/// A file written here is a fixed point of msgmerge, so <c>sgx update</c> after an import changes nothing, and a no-op update leaves the
/// files byte for byte as they are.
/// </remarks>
internal static class PoWriter
{
    /// <summary>The page width of gettext's writer.</summary>
    public const int PageWidth = 79;

    /// <summary>U+2068 FIRST STRONG ISOLATE, which gettext writes before a file name with spaces in a reference.</summary>
    public const char FirstStrongIsolate = '\u2068';

    /// <summary>U+2069 POP DIRECTIONAL ISOLATE, which gettext writes after a file name with spaces in a reference.</summary>
    public const char PopDirectionalIsolate = '\u2069';

    private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

    /// <summary>
    /// Writes a file to text.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <returns>The text, LF line ends.</returns>
    public static string Write(PoFile file)
    {
        var builder = new StringBuilder();
        var first = true;
        if (file.Header != null)
        {
            WriteEntry(builder, file.Header);
            first = false;
        }

        foreach (var obsolete in new[] { false, true })
        {
            foreach (var entry in file.Entries)
            {
                // msgcat and msgmerge drop an obsolete entry whose msgstr (or msgstr[0]) is empty.
                if (entry.IsObsolete != obsolete || (obsolete && (entry.Translations.Count == 0 || entry.Translations[0].Length == 0)))
                {
                    continue;
                }

                if (!first)
                {
                    builder.Append('\n');
                }

                WriteEntry(builder, entry);
                first = false;
            }
        }

        return builder.ToString();
    }

    /// <summary>
    /// Gets the bytes of a file: UTF-8 without a byte order mark.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <returns>The bytes.</returns>
    public static byte[] GetBytes(PoFile file)
    {
        return Utf8.GetBytes(Write(file));
    }

    /// <summary>
    /// Escapes a string as gettext writes it: backslash, double quote and the seven C control escapes; every other character raw.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The escaped text.</returns>
    public static string Escape(string value)
    {
        return Escape(value, null, 0, out _);
    }

    /// <summary>
    /// Writes one keyword and its string, wrapped as gettext wraps it.
    /// </summary>
    /// <param name="builder">The builder.</param>
    /// <param name="prefix">The line prefix: empty, <c>#~ </c>, <c>#| </c> or <c>#~| </c>.</param>
    /// <param name="keyword">The keyword, such as <c>msgid</c> or <c>msgstr[1]</c>.</param>
    /// <param name="value">The value.</param>
    /// <param name="wrap">Whether long lines are wrapped (no <c>no-wrap</c> flag).</param>
    /// <param name="formatLanguage">The format language of the entry, whose directives gettext does not break (see <see cref="FormatDirectives"/>).</param>
    public static void WriteString(StringBuilder builder, string prefix, string keyword, string value, bool wrap, string? formatLanguage = null)
    {
        if (value.Length == 0)
        {
            builder.Append(prefix).Append(keyword).Append(" \"\"\n");
            return;
        }

        var portions = SplitPortions(value);
        var afterBreak = prefix.Length + 1;
        var width = (wrap ? PageWidth : int.MaxValue / 2) - 1 - afterBreak;
        var first = true;
        var directives = wrap ? FormatDirectives.GetProhibitedBreaks(value, formatLanguage) : null;
        var offset = 0;
        for (var index = 0; index < portions.Count; index++)
        {
            var escaped = Escape(portions[index], directives, offset, out var prohibited);
            offset += portions[index].Length;
            var startColumn = first ? prefix.Length + keyword.Length + 1 + 1 - afterBreak : prefix.Length + 1 - afterBreak;
            var breaks = LineBreaker.Layout(escaped, prohibited, width, startColumn);
            if (first && (portions.Count > 1 || startColumn > width || breaks.Count > 0))
            {
                builder.Append(prefix).Append(keyword).Append(" \"\"\n");
                first = false;
                startColumn = prefix.Length + 1 - afterBreak;
                breaks = LineBreaker.Layout(escaped, prohibited, width, startColumn);
            }

            builder.Append(prefix);
            if (first)
            {
                builder.Append(keyword).Append(' ');
                first = false;
            }

            builder.Append('"');
            var start = 0;
            foreach (var position in breaks)
            {
                builder.Append(escaped, start, position - start).Append("\"\n").Append(prefix).Append('"');
                start = position;
            }

            builder.Append(escaped, start, escaped.Length - start).Append("\"\n");
        }
    }

    private static void WriteEntry(StringBuilder builder, PoEntry entry)
    {
        var hasTranslation = entry.Translations.Count > 0 && entry.Translations[0].Length > 0;
        var flags = PoFlags.Normalize(entry.Flags, hasTranslation);
        var isFuzzy = flags.Contains(PoEntry.FuzzyFlag);
        var wrap = !flags.Contains(PoFlags.NoWrap);
        var language = PoFlags.GetFormatLanguage(flags);
        foreach (var comment in entry.TranslatorComments)
        {
            builder.Append(comment.Length == 0 ? "#\n" : "# " + comment + "\n");
        }

        foreach (var comment in entry.ExtractedComments)
        {
            builder.Append(comment.Length == 0 ? "#.\n" : "#. " + comment + "\n");
        }

        WriteReferences(builder, entry.References);
        if (flags.Count > 0)
        {
            builder.Append("#, ").Append(string.Join(", ", flags)).Append('\n');
        }

        if (isFuzzy)
        {
            var previousPrefix = entry.IsObsolete ? "#~| " : "#| ";
            WriteOptional(builder, previousPrefix, "msgctxt", entry.PreviousContext, wrap, language);
            WriteOptional(builder, previousPrefix, "msgid", entry.PreviousId, wrap, language);
            WriteOptional(builder, previousPrefix, "msgid_plural", entry.PreviousIdPlural, wrap, language);
        }

        var prefix = entry.IsObsolete ? "#~ " : string.Empty;

        // msgcat applies the format language to msgctxt too.
        WriteOptional(builder, prefix, "msgctxt", entry.Context, wrap, language);
        WriteString(builder, prefix, "msgid", entry.Id, wrap, language);
        if (entry.IdPlural != null)
        {
            WriteString(builder, prefix, "msgid_plural", entry.IdPlural, wrap, language);
            var count = entry.Translations.Count == 0 ? 1 : entry.Translations.Count;
            for (var index = 0; index < count; index++)
            {
                var keyword = "msgstr[" + index.ToString(CultureInfo.InvariantCulture) + "]";
                WriteString(builder, prefix, keyword, index < entry.Translations.Count ? entry.Translations[index] : string.Empty, wrap, language);
            }
        }
        else
        {
            WriteString(builder, prefix, "msgstr", entry.Translations.Count == 0 ? string.Empty : entry.Translations[0], wrap, language);
        }
    }

    private static void WriteOptional(StringBuilder builder, string prefix, string keyword, string? value, bool wrap, string? formatLanguage)
    {
        if (value != null)
        {
            WriteString(builder, prefix, keyword, value, wrap, formatLanguage);
        }
    }

    private static void WriteReferences(StringBuilder builder, List<string> references)
    {
        if (references.Count == 0)
        {
            return;
        }

        // As gettext's message_print_comment_filepos: a leading "./" is dropped, a file name with spaces or tabs is enclosed in U+2068 and
        // U+2069, and lines are filled by the UTF-8 byte length of the file name and line number (the isolates not counted).
        builder.Append("#:");
        var column = 2;
        foreach (var reference in references)
        {
            SplitReference(reference, out var file, out var line);
            var length = Utf8.GetByteCount(file) + line.Length + 1;
            if (column > 2 && column + length > PageWidth)
            {
                builder.Append("\n#:");
                column = 2;
            }

            builder.Append(' ');
            if (file.Contains(' ', System.StringComparison.Ordinal) || file.Contains('\t', System.StringComparison.Ordinal))
            {
                builder.Append(FirstStrongIsolate).Append(file).Append(PopDirectionalIsolate);
            }
            else
            {
                builder.Append(file);
            }

            builder.Append(line);
            column += length;
        }

        builder.Append('\n');
    }

    private static void SplitReference(string reference, out string file, out string line)
    {
        // A reference is file:line, as gettext reads it (the line number is the digits after the last colon), or a file alone.
        var colon = reference.LastIndexOf(':');
        var hasLine = colon > 0 && colon < reference.Length - 1;
        for (var index = colon + 1; hasLine && index < reference.Length; index++)
        {
            hasLine = char.IsAsciiDigit(reference[index]);
        }

        file = hasLine ? reference.Substring(0, colon) : reference;
        line = hasLine ? reference.Substring(colon) : string.Empty;
        while (file.StartsWith("./", System.StringComparison.Ordinal))
        {
            file = file.Substring(2);
        }
    }

    private static List<string> SplitPortions(string value)
    {
        var portions = new List<string>();
        var start = 0;
        for (var index = 0; index < value.Length; index++)
        {
            if (value[index] == '\n')
            {
                portions.Add(value.Substring(start, index + 1 - start));
                start = index + 1;
            }
        }

        if (start < value.Length)
        {
            portions.Add(value.Substring(start));
        }

        return portions;
    }

    private static string Escape(string value, bool[]? directives, int offset, out bool[] prohibited)
    {
        var index = offset;
        var builder = new StringBuilder(value.Length + 8);
        var flags = new List<bool>(value.Length + 8);
        foreach (var character in value)
        {
            var escape = character switch
            {
                '\a' => 'a',
                '\b' => 'b',
                '\f' => 'f',
                '\n' => 'n',
                '\r' => 'r',
                '\t' => 't',
                '\v' => 'v',
                '\\' => '\\',
                '"' => '"',
                _ => '\0',
            };

            if (escape == '\0')
            {
                builder.Append(character);
                flags.Add(directives != null && directives[index++]);
                continue;
            }

            // gettext's writer forbids a break inside an escape, not before it: the backslash breaks as its line break class allows. Only the
            // \n that ends a line stays with the text before it.
            builder.Append('\\').Append(escape);
            var isProhibited = directives != null && directives[index++];
            flags.Add(isProhibited || escape == 'n');
            flags.Add(true);
        }

        prohibited = flags.ToArray();
        return builder.ToString();
    }
}
