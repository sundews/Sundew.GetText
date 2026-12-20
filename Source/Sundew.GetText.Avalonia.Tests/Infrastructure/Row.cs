// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Row.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Infrastructure;

/// <summary>
/// A row of an ItemsControl.
/// </summary>
/// <param name="Name">The name.</param>
/// <param name="Amount">A count, or <see langword="null"/> for none.</param>
public sealed record Row(string Name, object? Amount = null);
