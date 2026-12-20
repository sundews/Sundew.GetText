// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EndToEndTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.EndToEnd;

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.CommandLine;
using Sundew.GetText.Extractor.Po;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The done-when scenario in small (12.6) with GNU gettext: extract, update, compile, a code change, extract and update again, export
/// gives only the new and changed texts, two translators' deltas from the same base imported in either order give the same file without
/// conflicts, a re-import changes nothing, update leaves the imported file untouched, compile, <c>stats --check</c>.
/// </summary>
public class EndToEndTest
{
    [Test]
    [RequiresGettext]
    public async Task Run_When_TheCodeChanges_Then_TheCatalogsFollowAndANoOpUpdateChangesNothing()
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><UseWPF>true</UseWPF></PropertyGroup>
              <ItemGroup><ProjectReference Include="..\Sundew.GetText\Sundew.GetText.csproj" /></ItemGroup>
            </Project>
            """);
        WriteCode(folder, "Texts.L(\"Save the document\"), Texts.L(\"Delete\"), Texts.L($\"Hello {name}\")");
        folder.Write("App/Views/Main.xaml", """
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:sgt="https://github.com/sundews/Sundew.GetText">
              <TextBlock Text="{sgt:Localize 'Export to {Format}', {Binding Format}}" />
            </UserControl>
            """);
        var pot = folder.GetPath("App/Catalogs/App.pot");
        var po = folder.GetPath("App/Catalogs/da.po");
        var mo = folder.GetPath("App/Catalogs/da.mo");

        (await Sgx(folder, "extract", "--creation-date", "2026-12-19 00:00+0000", "App")).ExitCode.Should().Be(ExitCodes.Success);
        CreatePo(pot, po);
        (await Sgx(folder, "update", "App")).ExitCode.Should().Be(ExitCodes.Success);
        Translate(po, new Dictionary<string, string> { ["Save the document"] = "Gem dokumentet", ["Delete"] = "Slet", ["Hello {name}"] = "Hej {name}", ["Export to {Format}"] = "Eksportér til {Format}" });
        (await Sgx(folder, "compile", "App")).ExitCode.Should().Be(ExitCodes.Success);
        RealGettextTest.ReadMo(mo).Translations.Keys.Should().Contain(new[] { "Save the document", "Delete", "Hello {name}", "Export to {Format}" });

        // The code changes: one text reworded, one added, one removed.
        WriteCode(folder, "Texts.L(\"Save the current document\"), Texts.L($\"Hello {name}\"), Texts.L($\"Exported {count} rows\")");
        (await Sgx(folder, "extract", "--creation-date", "2026-12-20 00:00+0000", "App")).ExitCode.Should().Be(ExitCodes.Success);
        var stale = await Sgx(folder, "stats", "App");
        var update = await Sgx(folder, "update", "App");

        stale.ExitCode.Should().Be(ExitCodes.Findings, stale.All);
        update.ExitCode.Should().Be(ExitCodes.Success, update.All);
        update.Output.Should().Contain("Updated: " + po + " +2 ~1 -2 guard:0 rename:0");
        var updated = PoReader.ReadFile(po);
        updated.HeaderFields.Get("POT-Creation-Date").Should().Be("2026-12-20 00:00+0000");
        updated.Find(new PoKey(null, "Save the current document"))!.Should().Match<PoEntry>(x => x.IsFuzzy && x.PreviousId == "Save the document" && x.Translations[0] == "Gem dokumentet");
        updated.Find(new PoKey(null, "Exported {count} rows"))!.Translations.Single().Should().BeEmpty();
        updated.Entries.Should().Contain(x => x.IsObsolete && x.Id == "Delete");

        // Export gives exactly the reworded text (fuzzy, with its word diff) and the added one (untranslated).
        var export = await Sgx(folder, "export", "App");
        var delta = folder.GetPath("App/Catalogs/da.delta.po");
        export.ExitCode.Should().Be(ExitCodes.Success, export.All);
        var exported = PoReader.ReadFile(delta);
        exported.Entries.Select(x => x.Id).Should().BeEquivalentTo("Exported {count} rows", "Save the current document");
        exported.Find(new PoKey(null, "Save the current document"))!.Should().Match<PoEntry>(x => x.IsFuzzy && x.ExtractedComments.Contains("sgx-diff: msgid Save the {+current+} document"));

        // Two translators get the same delta and translate one entry each; their deltas are imported in either order into two copies.
        var second = folder.GetPath("Translator2/da.delta.po");
        Directory.CreateDirectory(Path.GetDirectoryName(second)!);
        File.Copy(delta, second);
        File.Copy(folder.GetPath("App/Catalogs/da.delta.json"), folder.GetPath("Translator2/da.delta.json"));
        Fill(delta, "Save the current document", "Gem det aktuelle dokument");
        Fill(second, "Exported {count} rows", "Eksporterede {count} rækker");
        var copy = folder.GetPath("Copy/da.po");
        Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
        File.Copy(po, copy);
        var importA = await Sgx(folder, "import", "--po", po, delta, second);
        var importB = await Sgx(folder, "import", "--po", copy, second, delta);
        var translated = File.ReadAllBytes(po);
        var reimport = await Sgx(folder, "import", delta);

        importA.ExitCode.Should().Be(ExitCodes.Success, importA.All);
        importB.ExitCode.Should().Be(ExitCodes.Success, importB.All);
        importA.All.Should().NotContain("CONFLICT");
        importB.All.Should().NotContain("CONFLICT");
        File.ReadAllBytes(copy).Should().Equal(translated);
        reimport.ExitCode.Should().Be(ExitCodes.Success, reimport.All);
        reimport.Output.Should().Contain("  same 'Save the current document'").And.Contain("Unchanged: " + po);
        File.ReadAllBytes(po).Should().Equal(translated);

        // The imported file is written as msgmerge writes it: update leaves it as it is.
        var noOp = await Sgx(folder, "update", "App");
        var compile = await Sgx(folder, "compile", "App");
        var check = await Sgx(folder, "stats", "--check", "App");

        noOp.Output.Should().Contain("Unchanged: " + po);
        File.ReadAllBytes(po).Should().Equal(translated);
        compile.ExitCode.Should().Be(ExitCodes.Success, compile.All);
        var translations = RealGettextTest.ReadMo(mo).Translations;
        translations["Save the current document"].Should().Equal("Gem det aktuelle dokument");
        translations["Exported {count} rows"].Should().Equal("Eksporterede {count} rækker");
        translations.Should().NotContainKey("Delete");
        check.ExitCode.Should().Be(ExitCodes.Success, check.All);
        check.Output.Should().Contain("in step, msgfmt -c passed");
    }

    private static Task<SgxRunResult> Sgx(TempFolder folder, params string[] arguments)
    {
        return SgxRun.WithRealToolsAsync(folder.Path, arguments);
    }

    private static void WriteCode(TempFolder folder, string texts)
    {
        folder.Write("App/Code.cs", "using Sundew.GetText;\n\npublic static class Code\n{\n    public static object[] Run(string name, int count) => new object[] { " + texts + " };\n}\n");
    }

    private static void CreatePo(string pot, string po)
    {
        var file = PoReader.ReadFile(pot);
        var header = file.HeaderFields;
        header.Set("Language", "da");
        header.Set("Plural-Forms", "nplurals=2; plural=(n != 1);");
        File.WriteAllBytes(po, PoWriter.GetBytes(file));
    }

    private static void Fill(string delta, string id, string translation)
    {
        var file = PoReader.ReadFile(delta);
        var entry = file.Find(new PoKey(null, id))!;
        entry.Translations[0] = translation;
        entry.SetFuzzy(false);
        entry.PreviousId = null;
        File.WriteAllBytes(delta, PoWriter.GetBytes(file));
    }

    private static void Translate(string po, Dictionary<string, string> translations)
    {
        var file = PoReader.ReadFile(po);
        foreach (var entry in file.Entries.Where(x => !x.IsObsolete && translations.ContainsKey(x.Id)))
        {
            entry.Translations.Clear();
            entry.Translations.Add(translations[entry.Id]);
            entry.SetFuzzy(false);
            entry.PreviousContext = null;
            entry.PreviousId = null;
            entry.PreviousIdPlural = null;
        }

        File.WriteAllBytes(po, PoWriter.GetBytes(file));
    }
}
