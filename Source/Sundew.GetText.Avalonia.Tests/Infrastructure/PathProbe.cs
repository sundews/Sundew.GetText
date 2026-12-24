// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PathProbe.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Infrastructure;

using global::Avalonia.Controls;
using global::Avalonia.Data;

/// <summary>
/// Keeps a binding as the XAML compiler made it, next to its path as written.
/// </summary>
public sealed class PathProbe : Control
{
    [AssignBinding]
    public BindingBase? Binding { get; set; }

    public string? Written { get; set; }
}
