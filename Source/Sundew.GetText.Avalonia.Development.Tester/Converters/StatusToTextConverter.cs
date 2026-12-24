// --------------------------------------------------------------------------------------------------------------------
// <copyright file="StatusToTextConverter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester.Converters;

using System;
using System.Globalization;
using global::Avalonia.Data.Converters;
using Sundew.GetText.Avalonia.Development.Tester.ViewModels;

/// <summary>
/// Q: maps a <see cref="JobStatus"/> to the text to translate, which {sgt:Localize Converter=...} translates; it translates nothing itself.
/// </summary>
public sealed class StatusToTextConverter : IValueConverter
{
    /// <inheritdoc/>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return (ToStatus(value), parameter as string) switch
        {
            (JobStatus.InProgress, "Short") => Texts.Localizable("Short", "Busy"),
            (JobStatus.InProgress, _) => Texts.Localizable("Status", "Working…"),
            (JobStatus.Done, _) => Texts.Localizable("Finished"),
            (JobStatus.Idle, _) => Texts.Localizable("Waiting"),
            _ => Texts.Localizable("Unknown"),
        };
    }

    /// <inheritdoc/>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException("A text cannot be converted back.");
    }

    private static JobStatus? ToStatus(object? value)
    {
        // Q6 gives the constant Value=Done, which arrives as a string.
        return value switch
        {
            JobStatus status => status,
            string text when Enum.TryParse<JobStatus>(text, out var parsed) => parsed,
            _ => null,
        };
    }
}
