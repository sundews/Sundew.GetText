// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestPaths.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Infrastructure;

using System;
using System.IO;

/// <summary>
/// The paths of the test data copied to the output folder.
/// </summary>
public static class TestPaths
{
    /// <summary>
    /// Gets the full path of a file below <c>TestData</c>.
    /// </summary>
    /// <param name="relativePath">The path below TestData, with '/'.</param>
    /// <returns>The full path.</returns>
    public static string Get(string relativePath)
    {
        return Path.Combine(AppContext.BaseDirectory, "TestData", relativePath.Replace('/', Path.DirectorySeparatorChar));
    }
}
