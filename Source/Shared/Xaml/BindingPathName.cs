// --------------------------------------------------------------------------------------------------------------------
// <copyright file="BindingPathName.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;

/// <summary>
/// Derives the name of a XAML argument from its binding path (named placeholders, rule 3): the last segment, so <c>Done</c>,
/// <c>Sub.Done</c> and <c>Items[0].Done</c> are all <c>Done</c>.
/// </summary>
/// <remarks>
/// Shared by the WPF and Avalonia generators, which check the names at build time, and their run times, which read the paths from the
/// binding objects, so both name an argument alike. The rule is that of the WinUI generator's ArgumentNameDeriver.
/// </remarks>
internal static class BindingPathName
{
    /// <summary>
    /// Derives the name from a binding path.
    /// </summary>
    /// <param name="path">The path, or <see langword="null"/>.</param>
    /// <param name="error">Why no name can be derived, or <see langword="null"/>.</param>
    /// <returns>The name, or <see langword="null"/> when the path has none.</returns>
    public static string? Derive(string? path, out string? error)
    {
        error = null;
        path = path?.Trim();
        if (path is null || path.Length == 0 || path == ".")
        {
            error = "the binding has no path";
            return null;
        }

        if (path.StartsWith("!", StringComparison.Ordinal))
        {
            error = "the path '" + path + "' is a negation";
            return null;
        }

        if (path.EndsWith(")", StringComparison.Ordinal))
        {
            error = "the path '" + path + "' ends in a function call or an attached property";
            return null;
        }

        if (path.EndsWith("]", StringComparison.Ordinal))
        {
            error = "the path '" + path + "' ends in an indexer";
            return null;
        }

        var last = path.Substring(path.LastIndexOf('.') + 1);
        var close = last.LastIndexOf(')');
        if (close >= 0)
        {
            last = last.Substring(close + 1);
        }

        if (!IsIdentifier(last))
        {
            error = "the last segment of the path '" + path + "' is not a name";
            return null;
        }

        return last;
    }

    /// <summary>
    /// Derives the name from an Avalonia binding path, whose stream operator <c>^</c> (<c>Done^</c>, <c>Task^.Done</c>) is not part of a
    /// name: the path without it, by <see cref="Derive"/>.
    /// </summary>
    /// <param name="path">The path, or <see langword="null"/>.</param>
    /// <param name="error">Why no name can be derived, or <see langword="null"/>.</param>
    /// <returns>The name, or <see langword="null"/> when the path has none.</returns>
    public static string? DeriveAvalonia(string? path, out string? error)
    {
        return Derive(path?.Replace("^", string.Empty), out error);
    }

    /// <summary>
    /// Determines whether a text is an identifier.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> for an identifier.</returns>
    public static bool IsIdentifier(string text)
    {
        if (text.Length == 0 || !(char.IsLetter(text[0]) || text[0] == '_'))
        {
            return false;
        }

        foreach (var character in text)
        {
            if (!char.IsLetterOrDigit(character) && character != '_')
            {
                return false;
            }
        }

        return true;
    }
}
