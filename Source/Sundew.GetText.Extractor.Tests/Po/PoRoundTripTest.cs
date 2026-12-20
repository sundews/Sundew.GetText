// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PoRoundTripTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Po;

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Po;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Files written by msgmerge and msgcat of GNU gettext 1.0 (TestData/Golden, see its README.txt) are read and written back byte for
/// byte: sgx's writer lays out every entry as msgmerge does.
/// </summary>
public class PoRoundTripTest
{
    public static IEnumerable<string> GoldenFiles()
    {
        var folder = TestPaths.Get("Golden");
        var outputs = File.ReadAllLines(Path.Combine(folder, "outputs.txt")).Where(x => x.Length != 0 && !x.StartsWith('#'));
        return outputs.Select(x => x.Trim());
    }

    [Test]
    [MethodDataSource(nameof(GoldenFiles))]
    public void Write_When_ReadFromGettextOutput_Then_BytesAreIdentical(string relativePath)
    {
        var path = TestPaths.Get("Golden/" + relativePath);
        var expected = File.ReadAllText(path, new UTF8Encoding(false));

        var actual = PoWriter.Write(PoReader.Read(expected));

        actual.Should().Be(expected);
    }
}
