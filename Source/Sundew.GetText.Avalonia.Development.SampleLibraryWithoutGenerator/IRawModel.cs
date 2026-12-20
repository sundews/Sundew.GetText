// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IRawModel.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.SampleLibraryWithoutGenerator;

/// <summary>
/// What <see cref="RawControl"/> binds to (its x:DataType); the app's view model implements it.
/// </summary>
public interface IRawModel
{
    /// <summary>
    /// Gets the number of files done.
    /// </summary>
    int Done { get; }

    /// <summary>
    /// Gets the number of files.
    /// </summary>
    int Total { get; }
}
