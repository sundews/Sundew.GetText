// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveArgument.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;

/// <summary>
/// A live text among the arguments of a live translation, with the text it had when it was read.
/// </summary>
internal readonly struct LiveArgument
{
    public LiveArgument(ILocalized source, string text)
    {
        this.Source = source;
        this.Text = text;
    }

    public ILocalized Source { get; }

    public string Text { get; }

    /// <summary>
    /// Determines whether an argument is a live text.
    /// </summary>
    /// <param name="argument">The argument.</param>
    /// <returns><see langword="true"/> if it is one; otherwise, <see langword="false"/>.</returns>
    public static bool IsLive(object? argument)
    {
        // Strings and numbers are the usual arguments, and they implement many interfaces, which are all compared before the answer is no.
        return argument is not null and not string and not int and not long and ILocalized;
    }

    /// <summary>
    /// Determines whether any argument is a live text.
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    /// <returns><see langword="true"/> if there is one; otherwise, <see langword="false"/>.</returns>
    public static bool IsAnyLive(ReadOnlySpan<object?> arguments)
    {
        foreach (var argument in arguments)
        {
            if (IsLive(argument))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Reads the live texts among the arguments and replaces each by its text.
    /// </summary>
    /// <param name="arguments">The arguments: a copy, which is changed.</param>
    /// <returns>The live texts, each once, with the text read.</returns>
    public static LiveArgument[] Read(object?[] arguments)
    {
        var read = new LiveArgument[1];
        var count = 0;
        for (var i = 0; i < arguments.Length; i++)
        {
            if (!IsLive(arguments[i]))
            {
                continue;
            }

            var source = (ILocalized)arguments[i]!;
            var index = IndexOf(read, count, source);
            if (index < 0)
            {
                if (count == read.Length)
                {
                    Array.Resize(ref read, count * 2);
                }

                index = count++;
                read[index] = new LiveArgument(source, source.Text ?? string.Empty);
            }

            arguments[i] = read[index].Text;
        }

        if (count != read.Length)
        {
            Array.Resize(ref read, count);
        }

        return read;
    }

    /// <summary>
    /// Determines whether every live text still has the text that was read.
    /// </summary>
    /// <param name="read">The live texts.</param>
    /// <returns><see langword="true"/> if none has another text; otherwise, <see langword="false"/>.</returns>
    public static bool AreCurrent(LiveArgument[] read)
    {
        foreach (var argument in read)
        {
            if (!string.Equals(argument.Source.Text ?? string.Empty, argument.Text, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static int IndexOf(LiveArgument[] read, int count, ILocalized source)
    {
        for (var i = 0; i < count; i++)
        {
            if (ReferenceEquals(read[i].Source, source))
            {
                return i;
            }
        }

        return -1;
    }
}
