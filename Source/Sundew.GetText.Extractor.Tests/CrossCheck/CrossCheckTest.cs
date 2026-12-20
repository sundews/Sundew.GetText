// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CrossCheckTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.CrossCheck;

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Extractor, generator and run time agree (spec 12.3): the keys the corpus's calls look up when run are the keys sgx extracts from its
/// source, call by call, and the texts the generator registers for a <c>[LocalizedEnum]</c> enum are the texts sgx reads.
/// </summary>
public class CrossCheckTest
{
    [Test]
    public void Extract_When_CorpusIsRun_Then_RunTimeKeysAreTheExtractedKeys()
    {
        var runTime = Corpus.Run(new LocalizationManager(CultureInfo.InvariantCulture)).Select(GetKey).ToList();

        var extracted = ExtractionHarness.ExtractCSharp(File.ReadAllText(TestPaths.Get("CrossCheck/Corpus.cs")))
            .Texts.Select(x => (x.Domain ?? Texts.Domain) + "|" + (x.Context ?? "~") + "|" + x.Id + "|" + (x.IdPlural ?? "~"))
            .ToList();

        extracted.Should().Equal(runTime);
    }

    [Test]
    public void Read_When_EnumIsRegisteredByTheGenerator_Then_TheRegisteredTextsAreTheExtractedTexts()
    {
        var registered = Enum.GetValues<CorpusStatus>()
            .Select(x => EnumTexts.TryGet(x, out var text) ? text.Domain + "|" + text.Context + "|" + text.Text : "none")
            .Distinct()
            .ToList();

        var extracted = ExtractionHarness.ExtractCSharp(File.ReadAllText(TestPaths.Get("CrossCheck/CorpusStatus.cs")))
            .Texts.Select(x => Texts.Domain + "|" + x.Context + "|" + x.Id)
            .ToList();

        extracted.Should().Equal(registered);
    }

    private static string GetKey(object value)
    {
        return value switch
        {
            LocalizedPlural plural => plural.Domain + "|" + (plural.Context ?? "~") + "|" + plural.Text + "|" + plural.PluralText,
            LocalizedText text => text.Domain + "|" + (text.Context ?? "~") + "|" + text.Text + "|~",
            LocalizedFormat format => format.Domain + "|" + (format.Context ?? "~") + "|" + format.Text + "|~",
            _ => throw new InvalidOperationException("Unexpected " + value.GetType()),
        };
    }
}
