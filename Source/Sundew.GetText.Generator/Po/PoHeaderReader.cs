// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PoHeaderReader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Po;

using System;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis.Text;
using Sundew.GetText.Generator.Model;

/// <summary>
/// Reads the Plural-Forms header of a .po file: the header entry is the first entry, <c>msgid ""</c>.
/// </summary>
internal static class PoHeaderReader
{
    private const string PluralFormsName = "Plural-Forms:";

    /// <summary>
    /// Reads the Plural-Forms header of a .po file.
    /// </summary>
    /// <param name="path">The file path.</param>
    /// <param name="text">The file text, or <see langword="null"/> when it could not be read.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The header, or the reason there is none.</returns>
    public static PoHeader Read(string path, SourceText? text, CancellationToken cancellationToken)
    {
        if (text is null)
        {
            return new PoHeader(path, default, default, null, "the file could not be read");
        }

        var inHeaderMsgId = false;
        var inHeaderMsgStr = false;
        var header = new StringBuilder();
        TextLine? pluralLine = null;
        foreach (var line in text.Lines)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var content = line.ToString().Trim();
            if (content.Length == 0 || content[0] == '#')
            {
                if (inHeaderMsgStr)
                {
                    break;
                }

                continue;
            }

            if (inHeaderMsgStr)
            {
                if (content[0] != '"')
                {
                    break;
                }

                header.Append(Unquote(content));
                if (pluralLine is null && header.ToString().IndexOf(PluralFormsName, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    pluralLine = line;
                }

                continue;
            }

            if (content.StartsWith("msgid ", StringComparison.Ordinal) || content.StartsWith("msgctxt ", StringComparison.Ordinal))
            {
                if (inHeaderMsgId || content.StartsWith("msgctxt ", StringComparison.Ordinal) || Unquote(content.Substring(6).Trim()).Length != 0)
                {
                    return new PoHeader(path, line.Span, text.Lines.GetLinePositionSpan(line.Span), null, "the first entry is not the header (msgid \"\")");
                }

                inHeaderMsgId = true;
                continue;
            }

            if (inHeaderMsgId && content.StartsWith("msgstr ", StringComparison.Ordinal))
            {
                inHeaderMsgStr = true;
                header.Append(Unquote(content.Substring(7).Trim()));
                if (header.ToString().IndexOf(PluralFormsName, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    pluralLine = line;
                }

                continue;
            }

            if (inHeaderMsgId && content[0] == '"' && Unquote(content).Length != 0)
            {
                return new PoHeader(path, line.Span, text.Lines.GetLinePositionSpan(line.Span), null, "the first entry is not the header (msgid \"\")");
            }
        }

        var all = header.ToString();
        var start = all.IndexOf(PluralFormsName, StringComparison.OrdinalIgnoreCase);
        if (start < 0 || pluralLine is null)
        {
            return new PoHeader(path, default, default, null, inHeaderMsgStr ? "the header has no Plural-Forms line" : "the file has no header entry (msgid \"\")");
        }

        start += PluralFormsName.Length;
        var end = all.IndexOf('\n', start);
        var value = end < 0 ? all.Substring(start) : all.Substring(start, end - start);
        var span = pluralLine.Value.Span;
        return new PoHeader(path, span, text.Lines.GetLinePositionSpan(span), value.Trim(), null);
    }

    private static string Unquote(string quoted)
    {
        if (quoted.Length < 2 || quoted[0] != '"' || quoted[quoted.Length - 1] != '"')
        {
            return string.Empty;
        }

        var builder = new StringBuilder(quoted.Length);
        for (var i = 1; i < quoted.Length - 1; i++)
        {
            var character = quoted[i];
            if (character == '\\' && i + 1 < quoted.Length - 1)
            {
                i++;
                switch (quoted[i])
                {
                    case 'n':
                        builder.Append('\n');
                        break;
                    case 't':
                        builder.Append('\t');
                        break;
                    case 'r':
                        builder.Append('\r');
                        break;
                    default:
                        builder.Append(quoted[i]);
                        break;
                }

                continue;
            }

            builder.Append(character);
        }

        return builder.ToString();
    }
}
