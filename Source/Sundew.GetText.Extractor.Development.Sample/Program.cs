// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Program.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

using System.Diagnostics;
using System.Drawing;
using System.Runtime.CompilerServices;

using Sundew.GetText;

[assembly: InternalsVisibleTo("Sundew.GetText.Extractor.Tests")]

namespace Sundew.GetText.Extractor.Development.Sample;

// this code is not intendend to do anything useful, but serves as test input for GetText.Extractor tests only.
// be careful when changing anything such as adding or removing lines, as line numbers are used to map test results,
// but are hardcoded in Sundew.GetText.Extractor.Tests.Engine.ParserTests.cs
internal class Program
{
    internal static void Main(string[] args)
    {
        Debug.Assert(LineNumberCheck() == 25, "Tested Start line number");

        Catalog catalog = CatalogManager.Catalog;

        catalog.GetString("Simple literal string"); // Expected: line 29 : "Simple literal string"
        catalog.GetString("Simple literal string with param {0}", 123456); // Expected: line 30 : "Simple literal string with param"
        catalog.GetString($"Simple interpolated string", 123456); // Expected: line 31 : "Simple interpolated string"
        catalog.GetString($"Simple {123456} interpolated string"); // Expected: line 32 : "Simple {0} interpolated string"
        catalog.GetString($"{1} and {2} params interpolated string"); // Expected: line 33 : "{0} and {1} params interpolated string"
        catalog.GetString($"Nested interpolated string {"Literal string"} literal param"); // Expected: line 34 : "Nested interpolated string {0} literal param"
        catalog.GetString($"0 - Nested interpolated string {catalog.GetString("1 - Literal string")} param"); // Expected: line 35 : "0 - Nested interpolated string {0} param", "1 - Literal string"
        catalog.GetString($"0 - Another nested interpolated string with {catalog.GetString("1 - one literal string")} and {catalog.GetString("2 - another literal string")} param"); // Expected: line 36 : "0 - Another nested interpolated string with {0} and {1} param", "1 - one literal string", "2 - another literal string"
        catalog.GetString($"0 - Triple nested {catalog.GetString($"1 - double nested {catalog.GetString($"2 - single nested {catalog.GetString("3 - Inner literal string")}")}")}"); // Expected: line 37 : "0 - Triple nested {0}", "1 - double nested {0}", "2 - single nested {0}", "3 - Inner literal string"
        catalog.GetString($"Simple" + " concatenation"); // Expected: line 38 : "Simple concatenation"
        catalog.GetString($"first part" + " and " + "another part"); // Expected: line 39 : "first part and another part"

        // Test case to cover issue #44 https://github.com/perpetualKid/GetText.NET/issues/44
        string specifier = "Specifier";
        catalog.GetString($"{specifier}login {"username".Color(Color.White)} {"password".Color(Color.Green)} - Logs in using your username and password."); // Expected: line 43 : "{0}login {1} {2} - Logs in using your username and password."
        Debug.Assert(LineNumberCheck() == 44, "Tested End line number");
    }

    private static int LineNumberCheck([System.Runtime.CompilerServices.CallerLineNumber] int lineNumber = 0)
    {
        return lineNumber;
    }
}
