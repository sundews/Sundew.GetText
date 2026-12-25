// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogBuilderTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Extraction;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Extraction;
using Sundew.GetText.Extractor.Po;
using TUnit.Core;

/// <summary>
/// The .pot of a domain: sorted keys, merged references and comments, the format flag and the stable header.
/// </summary>
public class CatalogBuilderTest
{
    private const string Date = "2026-12-19 10:00+0000";
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "sgx-builder");
    private static readonly string Catalogs = Path.Combine(Root, "Catalogs");

    [Test]
    public void Build_When_Texts_Then_KeysAreSortedOrdinallyWithNoContextFirst()
    {
        var file = Build(Text(null, "b"), Text("Menu", "a"), Text(null, "B"), Text(string.Empty, "a"), Text(null, "a"));

        file.Entries.Select(x => (x.Context ?? "~") + "|" + x.Id).Should().Equal("~|B", "~|a", "~|b", "|a", "Menu|a");
    }

    [Test]
    public void Build_When_KeyIsUsedTwice_Then_ReferencesAndCommentsAreMergedInReferenceOrder()
    {
        var file = Build(
            Text(null, "Open", "Views/B.xaml", 4, "TRANSLATORS: b"),
            Text(null, "Open", "A.cs", 12, "TRANSLATORS: a"),
            Text(null, "Open", "A.cs", 3, "TRANSLATORS: a"),
            Text(null, "Open", "A.cs", 3));

        var entry = file.Entries.Single();
        entry.References.Should().Equal("../A.cs:3", "../A.cs:12", "../Views/B.xaml:4");
        entry.ExtractedComments.Should().Equal("TRANSLATORS: a", "TRANSLATORS: b");
    }

    [Test]
    [Arguments(":N2", null, "Format: {price:N2}")]
    [Arguments(":N2", ":C", "Format: {price:C} or {price:N2}")]
    [Arguments(":C", ":N2", "Format: {price:C} or {price:N2}")]
    [Arguments(":N2", ":N2", "Format: {price:N2}")]
    [Arguments(":N2", "", "Format: {price:N2} or {price}")]
    [Arguments("", ":N2", "Format: {price:N2} or {price}")]
    [Arguments("", "", null)]
    [Arguments(":a\r\nb", null, "Format: {price:a b}")]
    public void Build_When_TheMsgidDoesNotShowAFormat_Then_ANoteForTheTranslatorDoes(string first, string? second, string? expected)
    {
        var texts = new List<ExtractedText> { WithFormats("{price} each", ("price", first)) with { Comments = new[] { "TRANSLATORS: a price" } } };
        if (second != null)
        {
            texts.Add(WithFormats("{price} each", ("price", second)));
        }

        Build(texts.ToArray()).Entries.Single().ExtractedComments.Should().Equal(expected is null ? new[] { "TRANSLATORS: a price" } : new[] { "TRANSLATORS: a price", expected });
    }

    [Test]
    public void Build_When_SeveralPlaceholdersHaveFormats_Then_TheNoteHasTheOrderOfTheMsgid()
    {
        var file = Build(
            WithFormats("{total}: {price} x {count}", ("count", string.Empty), ("price", ":N2"), ("total", ":C")),
            WithFormats("{total}: {price} x {count}", ("total", ":C"), ("price", ":N0")));

        file.Entries.Single().ExtractedComments.Should().Equal("Format: {total:C}, {price:N0} or {price:N2}");
    }

    [Test]
    public void Build_When_AnotherUsageOfTheMsgidHasNoFormat_Then_TheNoteHasThePlainPlaceholderToo()
    {
        // {0} MB in XAML, and $"{a / b:N2} MB" in C#.
        var file = Build(Text(null, "{0} MB") with { IsFormatted = true }, WithFormats("{0} MB", ("0", ":N2")));

        file.Entries.Single().ExtractedComments.Should().Equal("Format: {0:N2} or {0}");
    }

    [Test]
    [Arguments("File", "../A.cs")]
    [Arguments("Never", "")]
    public void Build_When_Location_Then_ReferencesFollowIt(string location, string expected)
    {
        var diagnostics = new List<SgxDiagnostic>();
        var file = CatalogBuilder.Build("Domain", new[] { Text(null, "Open", "A.cs", 1), Text(null, "Open", "A.cs", 2) }, Catalogs, Enum.Parse<ReferenceLocation>(location), Date, diagnostics);

        string.Join(" ", file.Entries.Single().References).Should().Be(expected);
    }

    [Test]
    [Arguments("Open", false, null)]
    [Arguments("Open {name}", false, null)]
    [Arguments("Open", true, null)]
    [Arguments("Open {name}", true, PoFlags.PythonBraceFormat)]
    [Arguments("Open {0}", true, PoFlags.PythonBraceFormat)]
    [Arguments("Total: {0:N2}", true, PoFlags.CSharpFormat)]
    [Arguments("Total: {0,5}", true, PoFlags.CSharpFormat)]
    [Arguments("{name} and {0}", true, PoFlags.PythonBraceFormat)]
    [Arguments("Open {", true, null)]
    public void GetFormatFlag_When_Text_Then_TheFlagOfSection43(string id, bool isFormatted, string? expected)
    {
        CatalogBuilder.GetFormatFlag(id, null, isFormatted).Should().Be(expected);
    }

    [Test]
    public void Build_When_FormattedAtOneSiteOnly_Then_TheFlagIsSetAndItIsReported()
    {
        var diagnostics = new List<SgxDiagnostic>();

        var file = CatalogBuilder.Build("Domain", new[] { Text(null, "Hi {0}", "A.cs", 1), Text(null, "Hi {0}", "A.cs", 2) with { IsFormatted = true } }, Catalogs, ReferenceLocation.Full, Date, diagnostics);

        file.Entries.Single().Flags.Should().Equal(PoFlags.PythonBraceFormat);
        diagnostics.Select(x => x.Id).Should().Equal(SgxDiagnostics.FormattedMismatch);
    }

    [Test]
    public void Build_When_PluralsDiffer_Then_TheFirstIsKeptAndItIsReported()
    {
        var diagnostics = new List<SgxDiagnostic>();

        var file = CatalogBuilder.Build("Domain", new[] { Text(null, "One", "A.cs", 1) with { IdPlural = "Many" }, Text(null, "One", "B.cs", 1) with { IdPlural = "Lots" } }, Catalogs, ReferenceLocation.Full, Date, diagnostics);

        file.Entries.Single().IdPlural.Should().Be("Many");
        file.Entries.Single().Translations.Should().Equal(string.Empty, string.Empty);
        diagnostics.Select(x => x.Id).Should().Equal(SgxDiagnostics.PluralConflict);
    }

    [Test]
    public void Write_When_Built_Then_TheHeaderIsStableAndTheFileIsLf()
    {
        var file = Build(Text(null, "Open", "A.cs", 7, "TRANSLATORS: Toolbar."));

        PoWriter.Write(file).Should().Be("""
            # Translation template of Domain.
            # Generated by sgx from the sources; edit the sources, not this file.
            #, fuzzy
            msgid ""
            msgstr ""
            "Project-Id-Version: Domain\n"
            "Report-Msgid-Bugs-To: \n"
            "POT-Creation-Date: 2026-12-19 10:00+0000\n"
            "PO-Revision-Date: YEAR-MO-DA HO:MI+ZONE\n"
            "Last-Translator: FULL NAME <EMAIL@ADDRESS>\n"
            "Language-Team: LANGUAGE <LL@li.org>\n"
            "Language: \n"
            "MIME-Version: 1.0\n"
            "Content-Type: text/plain; charset=UTF-8\n"
            "Content-Transfer-Encoding: 8bit\n"
            "Plural-Forms: nplurals=INTEGER; plural=EXPRESSION;\n"

            #. TRANSLATORS: Toolbar.
            #: ../A.cs:7
            msgid "Open"
            msgstr ""

            """.ReplaceLineEndings("\n"));
    }

    private static PoFile Build(params ExtractedText[] texts)
    {
        return CatalogBuilder.Build("Domain", texts, Catalogs, ReferenceLocation.Full, Date, new List<SgxDiagnostic>());
    }

    private static ExtractedText WithFormats(string id, params (string Name, string Format)[] formats)
    {
        return Text(null, id) with { IsFormatted = true, Formats = formats.Select(x => new KeyValuePair<string, string>(x.Name, x.Format)).ToList() };
    }

    private static ExtractedText Text(string? context, string id, string path = "A.cs", int line = 1, string? comment = null)
    {
        return new ExtractedText(null, context, id, null, false, Path.Combine(Root, path), line, comment is null ? Array.Empty<string>() : new[] { comment });
    }
}
