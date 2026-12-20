// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PoReaderTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Po;

using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Po;
using TUnit.Core;

/// <summary>
/// The PO reader: escapes, comments, previous fields, obsolete entries, line ends and the errors msgmerge refuses too.
/// </summary>
public class PoReaderTest
{
    private const string Header = """
        msgid ""
        msgstr ""
        "Content-Type: text/plain; charset=UTF-8\n"

        """;

    [Test]
    public void Read_When_Escapes_Then_TheyAreResolved()
    {
        var file = PoReader.Read(Header + "\nmsgid \"a\\tb\\n\\\"q\\\"\\\\ \\101\\x42 \\303\\246\"\nmsgstr \"\"\n");

        file.Entries.Single().Id.Should().Be("a\tb\n\"q\"\\ AB æ");
    }

    [Test]
    public void Read_When_EntryHasEveryPart_Then_TheModelHoldsThem()
    {
        var file = PoReader.Read(Header + """

            # translator
            #. extracted
            #: a.cs:1 b.cs:2
            #, fuzzy, python-brace-format
            #| msgctxt "Old"
            #| msgid "Old {n} file"
            msgctxt "Ctx"
            msgid "{n} file"
            msgid_plural "{n} files"
            msgstr[0] "{n} fil"
            msgstr[1] "{n} filer"

            #~ msgid "Gone"
            #~ msgstr "Væk"

            """);

        var entry = file.Entries[0];
        entry.TranslatorComments.Should().Equal("translator");
        entry.ExtractedComments.Should().Equal("extracted");
        entry.References.Should().Equal("a.cs:1", "b.cs:2");
        entry.Flags.Should().Equal("fuzzy", "python-brace-format");
        entry.PreviousContext.Should().Be("Old");
        entry.PreviousId.Should().Be("Old {n} file");
        entry.Key.Should().Be(new PoKey("Ctx", "{n} file"));
        entry.IdPlural.Should().Be("{n} files");
        entry.Translations.Should().Equal("{n} fil", "{n} filer");
        file.Entries[1].IsObsolete.Should().BeTrue();
        file.Entries[1].Translations.Should().Equal("Væk");
        file.Header!.Translations[0].Should().Be("Content-Type: text/plain; charset=UTF-8\n");
    }

    [Test]
    public void Read_When_CrLfAndBom_Then_ItReadsAsLf()
    {
        var text = "\uFEFF" + (Header + "\nmsgid \"Open\"\nmsgstr \"Åbn\"\n").ReplaceLineEndings("\r\n");

        var file = PoReader.Read(text);

        file.Entries.Single().Translations.Should().Equal("Åbn");
    }

    [Test]
    public void Read_When_KeyIsDuplicated_Then_ItThrowsWithTheLine()
    {
        var act = () => PoReader.Read(Header + "\nmsgid \"Open\"\nmsgstr \"\"\n\nmsgid \"Open\"\nmsgstr \"\"\n");

        act.Should().Throw<PoFormatException>().Which.LineNumber.Should().Be(8);
    }

    [Test]
    public void ReadFile_When_TheBytesAreNotUtf8_Then_ItThrowsAPoFormatException()
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sgx-tests", "latin1-" + System.Guid.NewGuid().ToString("N") + ".po");
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllBytes(path, new byte[] { (byte)'m', (byte)'s', (byte)'g', (byte)'i', (byte)'d', (byte)' ', (byte)'"', 0xE6, (byte)'"', (byte)'\n' });
        try
        {
            var act = () => PoReader.ReadFile(path);

            act.Should().Throw<PoFormatException>().Which.Message.Should().Contain("not UTF-8");
        }
        finally
        {
            System.IO.File.Delete(path);
        }
    }

    [Test]
    public void Header_When_AFieldIsSet_Then_OnlyItsLineChanges()
    {
        var file = PoReader.Read("msgid \"\"\nmsgstr \"\"\n\"Project-Id-Version:x\\n\"\n\"language: da\\n\"\n\"Odd line\\n\"\n\"Last: 1\"\n");

        file.HeaderFields.Set("Language", "de");
        file.HeaderFields.Set("X-New", "yes");

        file.Header!.Translations[0].Should().Be("Project-Id-Version:x\nlanguage: de\nOdd line\nLast: 1\nX-New: yes\n");
    }

    [Test]
    public void Read_When_CharsetIsNotUtf8_Then_ItThrows()
    {
        var act = () => PoReader.Read("msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=ISO-8859-1\\n\"\n");

        act.Should().Throw<PoFormatException>();
    }
}
