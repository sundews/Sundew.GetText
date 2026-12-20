// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SampleTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Extraction.CSharp;

using System.IO;
using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The cases of the old extractor's parser tests, over the same sample program (Sundew.GetText.Extractor.Development.Sample), with the
/// msgids the run time builds now: holes are named after their expressions, and an interpolated string of constant strings is a constant.
/// </summary>
public class SampleTest
{
    [Test]
    [Arguments(29, "Simple literal string")]
    [Arguments(30, "Simple literal string with param {0}")]
    [Arguments(31, "Simple interpolated string")]
    [Arguments(32, "Simple {0} interpolated string")]
    [Arguments(33, "{0} and {1} params interpolated string")]
    [Arguments(34, "Nested interpolated string Literal string literal param")]
    [Arguments(35, "0 - Nested interpolated string {0} param\n1 - Literal string")]
    [Arguments(36, "0 - Another nested interpolated string with {0} and {1} param\n1 - one literal string\n2 - another literal string")]
    [Arguments(37, "0 - Triple nested {0}\n1 - double nested {0}\n2 - single nested {0}\n3 - Inner literal string")]
    [Arguments(38, "Simple concatenation")]
    [Arguments(39, "first part and another part")]
    [Arguments(43, "{specifier}login {1} {2} - Logs in using your username and password.")]
    public void Extract_When_SampleLine_Then_MsgIdsAreTheRunTimes(int line, string expected)
    {
        var result = ExtractionHarness.ExtractCSharp(File.ReadAllText(TestPaths.Get("Sample/Program.cs")));

        result.Texts.Where(x => x.Line == line).Select(x => x.Id).Should().Equal(expected.Split('\n'));
    }

    [Test]
    public void Extract_When_Sample_Then_EveryCallIsExtractedAndNothingElse()
    {
        var result = ExtractionHarness.ExtractCSharp(File.ReadAllText(TestPaths.Get("Sample/Program.cs")));

        result.Texts.Select(x => x.Line).Distinct().Should().Equal(29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 43);
        result.Texts.Should().HaveCount(18);
    }
}
