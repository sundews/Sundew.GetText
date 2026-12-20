// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ILibraryModel.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.SampleLibrary;

/// <summary>
/// What the library's controls bind to (the x:DataType of <see cref="LibraryControl"/>); the app's view model implements it.
/// </summary>
public interface ILibraryModel
{
    /// <summary>
    /// Gets the number of items.
    /// </summary>
    int FileCount { get; }
}
