// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Expect.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.Testing;

using System.Linq;

/// <summary>
/// The expected texts of '{Done} of {Total} files' per phase (en, da, da-changed, en-again).
/// </summary>
public static class Expect
{
    /// <summary>Gets the texts of the app's domain for the shared view model, whose values change from 3 of 10 to 4 of 12.</summary>
    public static string[] Changing { get; } = { English(3, 10), Danish(3, 10), Danish(4, 12), English(4, 12) };

    /// <summary>Gets the texts of the library's domain for the shared view model.</summary>
    public static string[] LibraryChanging { get; } = { English(3, 10), LibraryDanish(3, 10), LibraryDanish(4, 12), English(4, 12) };

    /// <summary>Gets the texts of a usage whose file is unknown: raw holes.</summary>
    public static string[] Raw { get; } = { "{Done} of {Total} files", "{Total} filer, {Done} er færdige", "{Total} filer, {Done} er færdige", "{Done} of {Total} files" };

    public static string English(int done, int total) => $"{done} of {total} files";

    public static string Danish(int done, int total) => $"{total} filer, {done} er færdige";

    public static string LibraryDanish(int done, int total) => $"{total} filer i alt, {done} færdige";

    public static string German(int done, int total) => $"{done} von {total} Dateien";

    /// <summary>Gets the texts of the app's domain for values that do not change.</summary>
    /// <param name="done">The done count.</param>
    /// <param name="total">The total.</param>
    /// <returns>The texts per phase.</returns>
    public static string[] Fixed(int done, int total) => new[] { English(done, total), Danish(done, total), Danish(done, total), English(done, total) };

    public static string[] Join(string[] first, string[] second) => first.Zip(second, (x, y) => x + "|" + y).ToArray();
}
