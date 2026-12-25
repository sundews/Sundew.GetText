// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConverterErrors.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

/// <summary>
/// The errors of the converters of {sgt:Localize} that were traced, so that a converter that fails for many values, or for each row of a
/// list, does not flood the trace.
/// </summary>
internal static class ConverterErrors
{
    // By converter, which is held weakly. An error is told from another by its type, as its message often has the value in it.
    private static readonly ConditionalWeakTable<object, HashSet<(string Domain, string? Context, string Text, Type ErrorType)>> Traced = new ConditionalWeakTable<object, HashSet<(string Domain, string? Context, string Text, Type ErrorType)>>();

    /// <summary>
    /// Determines whether an error is the first of its type for a converter and the text that uses it, and remembers it.
    /// </summary>
    /// <param name="converter">The converter.</param>
    /// <param name="request">The request of the text.</param>
    /// <param name="error">The error.</param>
    /// <returns><see langword="true"/> for the first error.</returns>
    public static bool IsFirst(object converter, LocalizationRequest request, Exception error)
    {
        var errors = Traced.GetValue(converter, static _ => new HashSet<(string Domain, string? Context, string Text, Type ErrorType)>());
        lock (errors)
        {
            return errors.Add((request.Domain, request.Context, request.Text, error.GetType()));
        }
    }
}
