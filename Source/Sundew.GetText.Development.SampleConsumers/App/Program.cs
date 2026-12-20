// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Program.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace App;

using System;
using System.Globalization;
using Sundew.GetText;

public static class Program
{
    public static int Main()
    {
        using var scope = new LocalizationManager(CultureInfo.GetCultureInfo("da")).Use();
        var count = 3;
        var done = 2;
        var total = 1;
        var checks = new (string Name, string Actual, string Expected)[]
        {
            ("L", L("Open"), "Åbn"),
            ("LC", LC("Menu", "Open"), "Åbn menu"),
            ("LN", LN("{0} file", "{0} files", count), "3 filer"),
            ("LN interpolated", LN($"{count} file", $"{count} files", count), "3 filer"),
            ("LN singular", LN("{0} file", "{0} files", 1), "1 fil"),
            ("LocalizedEnum", LocalizationManager.Current.GetEnumString(Status.InProgress), "I gang"),
            ("Lib", Lib.Greeting.Get(), "Hej fra biblioteket"),
            ("LN count hole", Recount(LN($"{done} of {total} file", $"{done} of {total} files", total), 9), "2 of 9 files"),
            ("Lib plural count", Recount(Lib.Greeting.Files(done, total), 9), "2 of 9 files"),
            ("LibNoPolySharp plural count", Recount(LibNoPolySharp.Counter.Files(done, total), 9), "2 of 9 files"),
        };

        var failures = 0;
        foreach (var check in checks)
        {
            var matches = string.Equals(check.Actual, check.Expected, StringComparison.Ordinal);
            failures += matches ? 0 : 1;
            Console.WriteLine($"{(matches ? "ok  " : "FAIL")} {check.Name}: {check.Actual}{(matches ? string.Empty : " (expected " + check.Expected + ")")}");
        }

        return failures == 0 ? 0 : 1;
    }

    // Decision 3: setting Count replaces the hole written like the count; the texts are not in the catalogs, so the English msgids show.
    private static string Recount(LocalizedPlural plural, long count)
    {
        plural.Count = count;
        return plural.Value;
    }
}
