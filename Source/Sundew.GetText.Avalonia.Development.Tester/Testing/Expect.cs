// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Expect.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Development.Tester.Testing;

/// <summary>
/// Expected texts per phase: en, da, da-changed (after the bound values changed), de, en-again.
/// </summary>
public static class Expect
{
    /// <summary>Gets the texts of '{Done} of {Total} files' in the app's domain, whose values change from 3 of 10 to 4 of 12.</summary>
    public static string[] Changing { get; } = { English(3, 10), Danish(3, 10), Danish(4, 12), German(4, 12), English(4, 12) };

    public static string English(int done, int total) => $"{done} of {total} files";

    public static string Danish(int done, int total) => $"{total} filer, {done} er færdige";

    public static string German(int done, int total) => $"{done} von {total} Dateien";

    /// <summary>
    /// Gets the texts of a text that does not depend on bound values.
    /// </summary>
    /// <param name="english">The English text.</param>
    /// <param name="danish">The Danish text.</param>
    /// <param name="german">The German text.</param>
    /// <returns>The texts per phase.</returns>
    public static string[] Constant(string english, string danish, string german) => new[] { english, danish, danish, german, english };
}
