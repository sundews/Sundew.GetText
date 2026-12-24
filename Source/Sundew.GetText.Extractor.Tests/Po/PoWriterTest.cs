// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PoWriterTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Po;

using System.Text;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Po;
using TUnit.Core;

/// <summary>
/// The PO writer lays strings out as msgmerge does and normalizes entries as msgmerge would.
/// </summary>
public class PoWriterTest
{
    [Test]
    [Arguments(71, false)]
    [Arguments(72, true)]
    public void WriteString_When_FirstLineIs79Or80Columns_Then_ItWrapsAt80(int length, bool wraps)
    {
        // msgid, a space and the quotes take 8 columns: 71 characters make a line of 79 (fits), 72 one of 80 (wraps).
        var text = Words(length);
        var builder = new StringBuilder();

        PoWriter.WriteString(builder, string.Empty, "msgid", text, true);

        builder.ToString().Should().Be(wraps ? "msgid \"\"\n\"" + text + "\"\n" : "msgid \"" + text + "\"\n");
    }

    [Test]
    [Arguments(77, false)]
    [Arguments(78, true)]
    public void WriteString_When_ContinuationIs77Or78Columns_Then_ItBreaksAt78(int length, bool breaks)
    {
        // A continuation line has the two quotes only: 77 characters fit, 78 break after the last space (index 69).
        var text = Words(length);
        var builder = new StringBuilder();

        PoWriter.WriteString(builder, string.Empty, "msgid", "a\n" + text, true);

        var expected = breaks ? "\"" + text.Substring(0, 70) + "\"\n\"" + text.Substring(70) + "\"\n" : "\"" + text + "\"\n";
        builder.ToString().Should().Be("msgid \"\"\n\"a\\n\"\n" + expected);
    }

    [Test]
    public void WriteString_When_NoBreakIsPossible_Then_TheTextStaysOnTheKeywordLine()
    {
        var text = new string('a', 100);
        var builder = new StringBuilder();

        PoWriter.WriteString(builder, string.Empty, "msgid", text, true);

        builder.ToString().Should().Be("msgid \"" + text + "\"\n");
    }

    [Test]
    [Arguments("p", null, true)]
    [Arguments("p", "python-brace", false)]
    [Arguments("ppppp", "python-brace", true)]
    [Arguments("p", "csharp", true)]
    public void WriteString_When_PythonBraceHasDirectives_Then_NoBreakBeforeTheBytesOfTheShortestDirective(string first, string? language, bool breaks)
    {
        // gettext 1.0 records python-brace directives relative to their own start: with {name} (6 bytes) the bytes 1 to 5 of the whole
        // string cannot start a line, so "p " stays with the long word that follows (probed with msgcat).
        var word = new string('a', 84);
        var text = first + " " + word + " {name}";
        var builder = new StringBuilder();

        PoWriter.WriteString(builder, string.Empty, "msgid", text, true, language);

        var expected = breaks ? "\"" + first + " \"\n\"" + word + " \"\n\"{name}\"\n" : "\"" + first + " " + word + " \"\n\"{name}\"\n";
        builder.ToString().Should().Be("msgid \"\"\n" + expected);
    }

    [Test]
    public void WriteString_When_TheLastLineBreakDoesNotFit_Then_ItStaysWithTheTextBeforeIt()
    {
        // The end of Latvian's Plural-Forms: a break is allowed after ';' but not right before the \n that ends the line.
        var text = new string('x', 73) + " 2);\n";
        var builder = new StringBuilder();

        PoWriter.WriteString(builder, string.Empty, "msgstr", text, true);

        builder.ToString().Should().Be("msgstr \"\"\n\"" + new string('x', 73) + " \"\n\"2);\\n\"\n");
    }

    [Test]
    [Arguments("csharp", "\"" + "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx \"\n\"{0:a b c d e f g h i j k} tail\"\n")]
    [Arguments("python-brace", "\"xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx {0:a b c d e f \"\n\"g h i j k} tail\"\n")]
    public void WriteString_When_CSharpDirectiveHasSpaces_Then_ItIsNotBroken(string language, string expected)
    {
        // csharp-format directives are kept whole; python-brace ones are not (gettext 1.0 marks them at the wrong offsets).
        var text = new string('x', 60) + " {0:a b c d e f g h i j k} tail";
        var builder = new StringBuilder();

        PoWriter.WriteString(builder, string.Empty, "msgid", text, true, language);

        builder.ToString().Should().Be("msgid \"\"\n" + expected);
    }

    [Test]
    public void Write_When_EntryIsNotTranslated_Then_FuzzyAndPreviousFieldsAreDropped()
    {
        var file = new PoFile(null);
        var entry = new PoEntry(null, "Open", null) { PreviousId = "Opened" };
        entry.Flags.AddRange(new[] { "my-flag", "no-wrap", "possible-csharp-format", "fuzzy", "python-brace-format" });
        entry.Translations.Add(string.Empty);
        file.Entries.Add(entry);

        var text = PoWriter.Write(file);

        text.Should().Be("#, python-brace-format, csharp-format, no-wrap\nmsgid \"Open\"\nmsgstr \"\"\n");
    }

    [Test]
    public void Write_When_ReferencesPassColumn79_Then_ANewLineStarts()
    {
        var file = new PoFile(null);
        var entry = new PoEntry(null, "Open", null);
        entry.References.AddRange(new[] { new string('a', 36) + ".cs:1", new string('b', 29) + ".cs:2", "c.cs:3" });
        entry.Translations.Add(string.Empty);
        file.Entries.Add(entry);

        var text = PoWriter.Write(file);

        text.Should().StartWith("#: " + entry.References[0] + " " + entry.References[1] + "\n#: c.cs:3\n");
    }

    [Test]
    public void Write_When_ReferencesHaveSpacesOrNonAsciiOrDotSlash_Then_TheyAreWrittenAsMsgcatWritesThem()
    {
        var file = new PoFile(null);
        var entry = new PoEntry(null, "Open", null);
        entry.References.AddRange(new[] { "./Sub Folder/Fil med mellemrum.cs:6", new string('æ', 30) + ".cs:1", new string('b', 10) + ".cs:2" });
        entry.Translations.Add(string.Empty);
        file.Entries.Add(entry);

        var text = PoWriter.Write(file);
        var read = PoReader.Read(text);

        // A name with a space is isolated (U+2068 ... U+2069); the 30 'æ' are 60 bytes, so the next reference starts a line.
        text.Should().StartWith("#: \u2068Sub Folder/Fil med mellemrum.cs\u2069:6\n#: " + entry.References[1] + "\n#: " + entry.References[2] + "\n");
        read.Entries[0].References.Should().Equal("Sub Folder/Fil med mellemrum.cs:6", entry.References[1], entry.References[2]);
    }

    [Test]
    public void Write_When_FlagsAreGettexts_Then_TheyAreKeptInGettextsOrder()
    {
        var file = PoReader.Read("#, fuzzy, sh-format, object-pascal-format, c++-format, no-c-format\nmsgid \"Open\"\nmsgstr \"Åbn\"\n");

        var text = PoWriter.Write(file);

        text.Should().StartWith("#, fuzzy, no-c-format, c++-format, sh-format, object-pascal-format\n");
    }

    private static string Words(int length)
    {
        var builder = new StringBuilder();
        while (builder.Length < length)
        {
            builder.Append(builder.Length % 10 == 9 ? ' ' : 'w');
        }

        // No trailing space: it would belong to the last piece.
        builder[length - 1] = 'x';
        return builder.ToString();
    }
}
