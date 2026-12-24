// --------------------------------------------------------------------------------------------------------------------
// <copyright file="JobProgressConverter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.Converters;

using System;
using System.Threading;
using Microsoft.UI.Xaml.Data;
using Sundew.GetText.WinUI.Development.Tester.ViewModels;

/// <summary>
/// W2 and FL: returns the progress of a <see cref="LiveJob"/>, a live text the bound job owns; {sgt:Localize} shows it as its text and follows it.
/// </summary>
public sealed partial class JobProgressConverter : IValueConverter
{
    private static int calls;

    /// <summary>
    /// Gets the number of conversions, which shows when an element translated again.
    /// </summary>
    public static int Calls => Volatile.Read(ref calls);

    /// <inheritdoc/>
    public object? Convert(object value, Type targetType, object parameter, string language)
    {
        Interlocked.Increment(ref calls);
        return value is LiveJob job ? job.Progress : null;
    }

    /// <inheritdoc/>
    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotSupportedException("A text cannot be converted back.");
    }
}
