// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MoFileParserTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Loaders;

using System.Collections.Generic;
using System.Text;
using System.IO;
using AwesomeAssertions;
using TUnit.Core;
using Sundew.GetText.Loaders;

[NotInParallel("ProcessWideState")]
public class MoFileParserTest
{
    private readonly string localesDir;

    public MoFileParserTest()
    {
        this.localesDir = Path.Combine(Directory.GetCurrentDirectory(), Path.Combine("TestResources", "locales"));
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    [Test]
    public void TestParsing()
    {
        using (var stream = File.OpenRead(Path.Combine(this.localesDir, Path.Combine("ru_RU", "Test.mo"))))
        {
            var parser = new MoFileParser();
            var parsedFile = parser.Parse(stream);
            TestLoadedTranslation(parsedFile.Translations);
        }
    }

    [Test]
    [Arguments(-1)]
    [Arguments(int.MaxValue)]
    public void Parse_When_TheStringCountDoesNotFitTheFile_Then_CatalogLoadingException(int stringCount)
    {
        // Review wf8: the count was allocated unchecked, so a corrupt file threw OverflowException or OutOfMemoryException.
        var bytes = File.ReadAllBytes(Path.Combine(this.localesDir, Path.Combine("ru_RU", "Test.mo")));
        System.BitConverter.GetBytes(stringCount).CopyTo(bytes, 8);
        using var stream = new MemoryStream(bytes);

        var act = () => new MoFileParser().Parse(stream);

        act.Should().Throw<CatalogLoadingException>();
    }

    [Test]
    public void TestBigEndianParsing()
    {
        using (var stream = File.OpenRead(Path.Combine(this.localesDir, Path.Combine("ru_RU", "Test_BigEndian.mo"))))
        {
            var parser = new MoFileParser();
            var parsedFile = parser.Parse(stream);
            TestLoadedTranslation(parsedFile.Translations);
        }
    }

    [Test]
    public void TestAutoEncoding()
    {
        using (var stream = File.OpenRead(Path.Combine(this.localesDir, Path.Combine("ru_RU", "Test_KOI8-R.mo"))))
        {
            var parser = new MoFileParser();
            var parsedFile = parser.Parse(stream);
            TestLoadedTranslation(parsedFile.Translations);
        }
    }

    [Test]
    public void TestManualEncoding()
    {
        using (var stream = File.OpenRead(Path.Combine(this.localesDir, Path.Combine("ru_RU", "Test_KOI8-R.mo"))))
        {
            var parser = new MoFileParser(Encoding.GetEncoding("KOI8-R"), false);
            var parsedFile = parser.Parse(stream);
            TestLoadedTranslation(parsedFile.Translations);
        }
    }

    private static void TestLoadedTranslation(IDictionary<string, string[]> dict)
    {
        dict["test"].Should().Equal(new[] { "тест" });
        dict["test2"].Should().Equal(new[] { "тест2" });
        dict["{0} minute"].Should().Equal(new[] { "{0} минута", "{0} минуты", "{0} минут" });
        dict["context1" + Catalog.CONTEXTGLUE + "test3"].Should().Equal(new[] { "тест3контекст1" });
        dict["context2" + Catalog.CONTEXTGLUE + "test3"].Should().Equal(new[] { "тест3контекст2" });
    }
}