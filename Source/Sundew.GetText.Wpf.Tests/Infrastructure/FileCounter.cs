// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FileCounter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests.Infrastructure;

using System.Windows;
using System.Windows.Controls;

/// <summary>
/// A control whose template shows its number of files.
/// </summary>
public sealed class FileCounter : Control
{
    /// <summary>
    /// The number of files.
    /// </summary>
    public static readonly DependencyProperty FileCountProperty = DependencyProperty.Register(nameof(FileCount), typeof(int), typeof(FileCounter));

    /// <summary>
    /// Gets or sets the number of files.
    /// </summary>
    public int FileCount
    {
        get => (int)this.GetValue(FileCountProperty);
        set => this.SetValue(FileCountProperty, value);
    }
}
