// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TranslatorComments.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Reads the comments for translators, marked as GNU's tools mark them: <c>TRANSLATORS:</c>. The <c>#.</c> lines keep the marker, as
/// xgettext does, one line per source line.
/// </summary>
internal static class TranslatorComments
{
    /// <summary>The marker that starts a comment for translators.</summary>
    public const string Marker = "TRANSLATORS:";

    /// <summary>
    /// Gets the comments of a C# text argument: the block of comments directly before the statement or member that holds it, from the first
    /// line that starts with the marker, and a trailing <c>//</c> comment with the marker on the argument's line.
    /// </summary>
    /// <param name="argument">The text argument.</param>
    /// <returns>The comment lines.</returns>
    public static List<string> Get(ExpressionSyntax argument)
    {
        var lines = new List<string>();
        SyntaxNode? holder = argument.FirstAncestorOrSelf<StatementSyntax>();
        holder ??= argument.FirstAncestorOrSelf<MemberDeclarationSyntax>();
        if (holder != null)
        {
            AddLeading(holder.GetFirstToken().LeadingTrivia, lines);
        }

        AddTrailing(argument, lines);
        return lines;
    }

    /// <summary>
    /// Gets the comments of a XAML element: an XML comment that starts with the marker and is the element's preceding sibling, with only
    /// whitespace between.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The comment lines.</returns>
    public static List<string> Get(XElement element)
    {
        var lines = new List<string>();
        var node = element.PreviousNode;
        while (node is XText text && string.IsNullOrWhiteSpace(text.Value))
        {
            node = node.PreviousNode;
        }

        if (node is XComment comment)
        {
            var value = comment.Value.Trim();
            if (value.StartsWith(Marker, StringComparison.Ordinal))
            {
                lines.AddRange(value.Split('\n').Select(x => x.Trim()).Where(x => x.Length != 0));
            }
        }

        return lines;
    }

    private static void AddLeading(SyntaxTriviaList trivia, List<string> lines)
    {
        // The comment block directly before the token: the comments after the last blank line.
        var block = new List<string>();
        var newLines = 0;
        foreach (var item in trivia)
        {
            if (item.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                newLines++;
                if (newLines >= 2)
                {
                    block.Clear();
                }

                continue;
            }

            if (item.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                continue;
            }

            if (item.IsKind(SyntaxKind.SingleLineCommentTrivia))
            {
                block.Add(item.ToString().Substring(2).Trim());
                newLines = 0;
                continue;
            }

            if (item.IsKind(SyntaxKind.MultiLineCommentTrivia))
            {
                var text = item.ToString();
                text = text.Substring(2, text.Length - 4);
                foreach (var line in text.Split('\n'))
                {
                    var trimmed = line.Trim().TrimStart('*').Trim();
                    if (trimmed.Length != 0)
                    {
                        block.Add(trimmed);
                    }
                }

                newLines = 0;
                continue;
            }

            // Directives and other trivia end a block.
            block.Clear();
            newLines = 0;
        }

        var start = block.FindIndex(x => x.StartsWith(Marker, StringComparison.Ordinal));
        if (start >= 0)
        {
            lines.AddRange(block.Skip(start));
        }
    }

    private static void AddTrailing(ExpressionSyntax argument, List<string> lines)
    {
        var tree = argument.SyntaxTree;
        var line = tree.GetLineSpan(argument.Span).StartLinePosition.Line;
        var token = argument.GetLastToken();
        while (true)
        {
            var next = token.GetNextToken();
            if (next.IsKind(SyntaxKind.None) || tree.GetLineSpan(next.Span).StartLinePosition.Line != line)
            {
                break;
            }

            token = next;
        }

        foreach (var trivia in token.TrailingTrivia)
        {
            if (trivia.IsKind(SyntaxKind.SingleLineCommentTrivia))
            {
                var text = trivia.ToString().Substring(2).Trim();
                if (text.StartsWith(Marker, StringComparison.Ordinal))
                {
                    lines.Add(text);
                }
            }
        }
    }
}
