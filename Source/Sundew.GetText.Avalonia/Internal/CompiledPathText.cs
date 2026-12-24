// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CompiledPathText.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Text;
using Avalonia.Data;

/// <summary>
/// Writes the path of a compiled binding as XAML does. Avalonia prints the name of an internal type for a stream operator (<c>^</c>) and a
/// negation (<c>!</c>), as in <c>TitleAvalonia.Data.TaskStreamPathElement`1[System.String]</c> for <c>Title^</c>.
/// </summary>
internal static class CompiledPathText
{
    private const string Negation = "Avalonia.Data.NotExpressionPathElement";
    private static readonly string[] Streams = { "Avalonia.Data.TaskStreamPathElement", "Avalonia.Data.ObservableStreamPathElement" };

    /// <summary>
    /// Gets the text of a path.
    /// </summary>
    /// <param name="path">The path, or <see langword="null"/>.</param>
    /// <returns>The text, or <see langword="null"/> without a path.</returns>
    public static string? Get(CompiledBindingPath? path)
    {
        var text = path?.ToString();
        if (text is null || text.IndexOf("PathElement", StringComparison.Ordinal) < 0)
        {
            return text;
        }

        text = text.Replace(Negation, "!", StringComparison.Ordinal);
        foreach (var stream in Streams)
        {
            text = ReplaceStreams(text, stream);
        }

        return text;
    }

    private static string ReplaceStreams(string text, string stream)
    {
        var start = text.IndexOf(stream, StringComparison.Ordinal);
        if (start < 0)
        {
            return text;
        }

        var builder = new StringBuilder(text.Length);
        var copiedUntil = 0;
        while (start >= 0)
        {
            builder.Append(text, copiedUntil, start - copiedUntil).Append('^');
            copiedUntil = SkipTypeArguments(text, start + stream.Length);
            start = text.IndexOf(stream, copiedUntil, StringComparison.Ordinal);
        }

        return builder.Append(text, copiedUntil, text.Length - copiedUntil).ToString();
    }

    private static int SkipTypeArguments(string text, int position)
    {
        // `1[System.Collections.Generic.List`1[System.String]]
        if (position >= text.Length || text[position] != '`')
        {
            return position;
        }

        var depth = 0;
        for (var index = position; index < text.Length; index++)
        {
            if (text[index] == '[')
            {
                depth++;
            }
            else if (text[index] == ']' && --depth == 0)
            {
                return index + 1;
            }
        }

        return text.Length;
    }
}
