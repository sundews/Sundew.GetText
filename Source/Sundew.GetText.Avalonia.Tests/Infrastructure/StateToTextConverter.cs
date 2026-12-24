// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StateToTextConverter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Infrastructure;

using System;
using System.Collections.Generic;
using System.Globalization;
using global::Avalonia.Data;
using global::Avalonia.Data.Converters;

/// <summary>
/// Maps a <see cref="JobState"/> to the text to translate in the domain <see cref="Domain"/>, and records its calls.
/// </summary>
public sealed class StateToTextConverter : IValueConverter
{
    /// <summary>The domain of the texts.</summary>
    public const string Domain = "AvConverter";

    /// <summary>
    /// Gets the calls: the value, the culture name and the parameter.
    /// </summary>
    public List<(object? Value, string Culture, object? Parameter)> Calls { get; } = new();

    /// <inheritdoc/>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        this.Calls.Add((value, culture.Name, parameter));
        var state = value switch
        {
            JobState jobState => jobState,
            string text when Enum.TryParse<JobState>(text, out var parsed) => parsed,
            _ => (JobState?)null,
        };
        return (state, value, parameter as string) switch
        {
            (_, "Nothing", _) => BindingOperations.DoNothing,
            (JobState.InProgress, _, "Short") => new LocalizableText(Domain, "Short", "Busy"),
            (JobState.InProgress, _, _) => new LocalizableText(Domain, "Status", "Working…"),
            (JobState.Idle, _, _) => new LocalizableText(Domain, null, "Waiting"),
            _ => new LocalizableText(Domain, null, "Unknown"),
        };
    }

    /// <inheritdoc/>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
