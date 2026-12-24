// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PoLoaderTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Loaders;

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using AwesomeAssertions;
using Sundew.GetText.Loaders;
using Sundew.GetText.Plural;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Loading .po files. That the result equals msgfmt's for every kind of file is checked with the real msgfmt by the tests of sgx.
/// </summary>
public class PoLoaderTest
{
    private const string Header = "msgid \"\"\nmsgstr \"\"\n\"Language: da\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\"Plural-Forms: nplurals=2; plural=(n != 1);\\n\"\n\n";

    [Test]
    public void Load_When_TheFileHasEveryKindOfEntry_Then_OnlyTheTranslatedOnesAreLoaded()
    {
        var catalog = Load(Header + """
            # translator
            #. extracted
            #: a.cs:1
            msgid "Open"
            msgstr "Åbn"

            msgctxt "Menu"
            msgid "Open"
            msgstr ""
            "Åbn\n"
            "\"menu\""

            msgid "{count} file"
            msgid_plural "{count} files"
            msgstr[0] "{count} fil"
            msgstr[1] ""

            #, fuzzy
            #| msgid "Safe"
            msgid "Save"
            msgstr "Gem"

            msgid "Close"
            msgstr ""

            #~ msgid "Old"
            #~ msgstr "Gammel"
            """);

        catalog.Translations.Keys.Should().BeEquivalentTo(string.Empty, "Open", "Menu" + Catalog.CONTEXTGLUE + "Open", "{count} file");
        catalog.Translations["Open"].Should().Equal("Åbn");
        catalog.Translations["Menu" + Catalog.CONTEXTGLUE + "Open"].Should().Equal("Åbn\n\"menu\"");
        catalog.Translations["{count} file"].Should().Equal("{count} fil", string.Empty);
        catalog.CultureInfo.Name.Should().Be("da");
        catalog.PluralRule.NumPlurals.Should().Be(2);
    }

    [Test]
    [Arguments("Test.po", "Test.mo")]
    [Arguments("Test_KOI8-R.po", "Test_KOI8-R.mo")]
    public void Load_When_TheMoOfTheFileIsCommitted_Then_TheTranslationsAreEqual(string poFile, string moFile)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var folder = Path.Combine(AppContext.BaseDirectory, "TestResources", "locales", "ru_RU");

        var actual = new Catalog(new PoLoader(Path.Combine(folder, poFile)), Cultures.Danish);
        var expected = new Catalog(new MoLoader(Path.Combine(folder, moFile)), Cultures.Danish);

        // The committed .mo files are older than msgfmt's changes of the header.
        actual.Translations.Remove(string.Empty);
        expected.Translations.Remove(string.Empty);
        actual.Translations.Should().BeEquivalentTo(expected.Translations);
        actual.Translations["test"].Should().Equal("тест");
        actual.PluralRule.NumPlurals.Should().Be(3);
        Enumerable.Range(0, 120).Select(x => actual.PluralRule.Evaluate(x)).Should().Equal(Enumerable.Range(0, 120).Select(x => expected.PluralRule.Evaluate(x)));
    }

    [Test]
    public void Load_When_ThereIsNoPluralFormsHeader_Then_TheGeneratorCreatesTheRule()
    {
        var generator = new CountingGenerator();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("msgid \"a\"\nmsgstr \"b\"\n"));
        var loader = new PoLoader(stream, generator);

        var catalog = new Catalog(loader, Cultures.Danish);

        loader.PluralRuleGenerator.Should().BeSameAs(generator);
        generator.Cultures.Should().Be(1);
        catalog.PluralRule.NumPlurals.Should().Be(7);
        stream.CanRead.Should().BeTrue();
    }

    [Test]
    public void Load_When_AStreamIsMalformed_Then_TheExceptionNamesTheLine()
    {
        var act = () => Load(Header + "msgid \"Open\"\nmsgstr \"Åbn\n");

        act.Should().Throw<CatalogLoadingException>().WithMessage("Line 8 of the PO file: the string has no closing quote.").Which.LineNumber.Should().Be(8);
    }

    [Test]
    public void Load_When_AFileIsMalformed_Then_TheExceptionNamesTheFileAndTheLine()
    {
        var path = Path.Combine(Path.GetTempPath(), "Sundew.GetText.Tests." + Guid.NewGuid().ToString("N") + ".po");
        File.WriteAllText(path, Header + "msgid \"Open\"\nmsgstr \"Åbn\"\nmsgid \"Open\"\nmsgstr \"Luk\"\n");
        try
        {
            var act = () => new Catalog(new PoLoader(path));

            act.Should().Throw<CatalogLoadingException>().WithMessage(path + "(9): the entry has the same msgid as the one at line 7.").Which.LineNumber.Should().Be(9);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public void Load_When_TheFileStartsWithAByteOrderMark_Then_TheExceptionSaysHowToSaveIt()
    {
        var act = () => Load("\uFEFF" + Header);

        act.Should().Throw<CatalogLoadingException>().WithMessage("*byte order mark*save it as UTF-8 without one*").Which.LineNumber.Should().Be(1);
    }

    [Test]
    public void Load_When_TheCharsetIsUnknown_Then_TheExceptionNamesItAndTheLine()
    {
        var act = () => Load("# comment\nmsgid \"\"\nmsgstr \"Content-Type: text/plain; charset=x-nonexistent\\n\"\n");

        act.Should().Throw<CatalogLoadingException>().WithMessage("Line 2*x-nonexistent*Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)*");
    }

    [Test]
    [Arguments("CP1251", 1251, "тест")]
    [Arguments("cp1255", 1255, "שלום")]
    [Arguments("CP932", 932, "表示ソ")]
    [Arguments("windows-1251", 1251, "тест")]
    public void Load_When_TheCharsetIsAWindowsCodePage_Then_TheNamesOfGettextAndOfDotNetAreKnown(string charset, int codePage, string text)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        using var stream = new MemoryStream(Encoding.GetEncoding(codePage).GetBytes("msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=" + charset + "\\n\"\n\nmsgid \"Open\"\nmsgstr \"" + text + "\"\n"));

        new Catalog(new PoLoader(stream)).Translations["Open"].Should().Equal(text);
    }

    [Test]
    [Arguments("CP0")]
    [Arguments("CP99999")]
    [Arguments("CP1251x")]
    [Arguments("CP")]
    public void Load_When_TheCharsetIsNoCodePage_Then_TheExceptionNamesIt(string charset)
    {
        var act = () => Load("msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=" + charset + "\\n\"\n");

        act.Should().Throw<CatalogLoadingException>().WithMessage("Line 1*\"" + charset + "\"*convert the catalog to UTF-8*");
    }

    [Test]
    [Arguments("msgid \"a\\n\"\nmsgstr \"b\"\n", 8, "the msgid and the msgstr do not both end with a line break (\\n)")]
    [Arguments("msgid \"a\"\nmsgid_plural \"as\"\nmsgstr[0] \"b\"\nmsgstr[1] \"\\nb\"\n", 9, "the msgid and the msgstr[1] do not both start with a line break (\\n)")]
    [Arguments("msgid \"a\"\n\n#: a.cs:1\nmsgid \"b\"\nmsgstr \"c\"\n", 7, "the entry has no msgstr directly after its msgid")]
    [Arguments("msgid \"a\\004b\"\nmsgstr \"c\"\n", 7, "the string holds the character \\004, which separates a context from its msgid in a catalog")]
    public void Load_When_MsgfmtWouldRefuseAnEntry_Then_TheExceptionSaysWhyAndNamesTheLine(string entry, int line, string message)
    {
        var act = () => Load(Header + entry);

        act.Should().Throw<CatalogLoadingException>().Where(x => x.Message == "Line " + line + " of the PO file: " + message + "." && x.LineNumber == line);
    }

    [Test]
    public void Load_When_TheHeaderNamesNoCharset_Then_OnlyAsciiIsRead()
    {
        Load("msgid \"a\"\nmsgstr \"b\"\n").Translations["a"].Should().Equal("b");
        var act = () => Load("msgid \"\"\nmsgstr \"Language: da\\n\"\n\nmsgid \"Open\"\nmsgstr \"Åbn\"\n");

        act.Should().Throw<CatalogLoadingException>().WithMessage("Line 4*not ASCII*charset=UTF-8\\n*");
    }

    [Test]
    public void Load_When_TheBytesAreNotOfTheCharset_Then_TheExceptionNamesTheLine()
    {
        var bytes = Encoding.Latin1.GetBytes(Header + "# blåbær\nmsgid \"Open\"\nmsgstr \"Åbn\"\n");
        using var stream = new MemoryStream(bytes);

        var act = () => new Catalog(new PoLoader(stream));

        act.Should().Throw<CatalogLoadingException>().WithMessage("Line 9*not valid utf-8*");
    }

    [Test]
    public void Load_When_TheMoHasAHeaderFieldTwice_Then_TheFirstOneCounts()
    {
        var bytes = MoWriter.Write("Language: da\nLanguage: de\n", Array.Empty<System.Collections.Generic.KeyValuePair<string, string[]>>());
        using var stream = new MemoryStream(bytes);

        new Catalog(new MoLoader(stream), Cultures.French).CultureInfo.Name.Should().Be("da");
    }

    private static Catalog Load(string po)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(po));
        return new Catalog(new PoLoader(stream), Cultures.French);
    }

    private sealed class CountingGenerator : IPluralRuleGenerator
    {
        public int Cultures { get; private set; }

        public IPluralRule CreateRule(CultureInfo cultureInfo)
        {
            this.Cultures++;
            return new PluralRule(7, _ => 0);
        }
    }
}
