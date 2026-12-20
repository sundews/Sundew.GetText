// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ArgumentAssembler.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;

/// <summary>
/// Puts an element's values in the argument order of a text (<see cref="LocalizationManager.GetArgumentNames"/>), route 1: by name from
/// the element form, by the names the generator derived for this XAML file, or by number for a numbered hole.
/// </summary>
/// <remarks>
/// A named hole whose value cannot be found by name gets the literal <c>{name}</c> as its value, so it shows raw: raw holes are acceptable,
/// swapped values never are. In particular, a file the run time cannot identify never falls back to the order of the ArgumentN.
/// </remarks>
internal static class ArgumentAssembler
{
    /// <summary>
    /// Gets the arguments of a text.
    /// </summary>
    /// <param name="holeNames">The argument names of the text, in argument order.</param>
    /// <param name="input">The element's values.</param>
    /// <param name="entry">The names the generator derived for the text in its XAML file, or <see langword="null"/> when there are none or the file is unknown.</param>
    /// <returns>The arguments.</returns>
    public static object?[] Assemble(IReadOnlyList<string> holeNames, ArgumentInput input, ArgumentNameEntry? entry)
    {
        var arguments = new object?[holeNames.Count];
        for (var index = 0; index < arguments.Length; index++)
        {
            arguments[index] = GetArgument(holeNames[index], input, entry);
        }

        return arguments;
    }

    /// <summary>
    /// Gets the value of one argument.
    /// </summary>
    /// <param name="name">The argument name.</param>
    /// <param name="input">The element's values.</param>
    /// <param name="entry">The derived names, or <see langword="null"/>.</param>
    /// <returns>The value, or the raw hole <c>{name}</c> when no value has the name.</returns>
    public static object? GetArgument(string name, ArgumentInput input, ArgumentNameEntry? entry)
    {
        foreach (var pair in input.Named)
        {
            if (string.Equals(pair.Key, name, StringComparison.Ordinal))
            {
                return pair.Value;
            }
        }

        if (entry != null)
        {
            var index = entry.IndexOf(name);
            if (index >= 0 && index < input.Arguments.Length)
            {
                return input.Arguments[index];
            }

            if (input.HasCount && string.Equals(entry.CountName, name, StringComparison.Ordinal))
            {
                return input.Count;
            }
        }

        if (TryParseNumber(name, out var number))
        {
            if (number == 0 && input.HasValue && (input.Arguments.Length == 0 || input.Arguments[0] is null))
            {
                // 'Status: {0}' with Localizations.Value: the (translated) value is the first argument.
                return input.Value;
            }

            if (number < input.Arguments.Length)
            {
                return input.Arguments[number];
            }
        }

        return "{" + name + "}";
    }

    private static bool TryParseNumber(string name, out int number)
    {
        number = 0;
        if (name.Length == 0 || name.Length > 6)
        {
            return false;
        }

        foreach (var character in name)
        {
            if (character < '0' || character > '9')
            {
                number = 0;
                return false;
            }

            number = (number * 10) + (character - '0');
        }

        return true;
    }
}
