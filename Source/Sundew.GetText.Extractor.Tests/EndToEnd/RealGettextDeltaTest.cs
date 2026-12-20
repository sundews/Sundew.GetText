// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RealGettextDeltaTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.EndToEnd;

using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.CommandLine;
using Sundew.GetText.Extractor.Po;
using Sundew.GetText.Extractor.Tests.Delta;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// <c>sgx import</c> with GNU gettext [plan: "a file that sgx import changed does not change again on the next sgx update"]: every kind of
/// imported entry (translated, still fuzzy with <c>#|</c>, machine-translated fuzzy without <c>#|</c>, a partial plural, a cleared guess, a
/// translator comment, a newer header) is written so that msgmerge leaves it as it is, and <c>msgfmt -c</c> passes on the result.
/// </summary>
public class RealGettextDeltaTest
{
    [Test]
    [RequiresGettext]
    public async Task Import_When_EveryKindOfEntryIsImported_Then_UpdateChangesNothingAndMsgfmtPasses()
    {
        using var folder = new TempFolder();
        folder.Write("App.pot", CreateTemplate());
        folder.Write("da.po", DeltaScenario.Header + DeltaScenario.Entries);
        var normalize = await SgxRun.WithRealToolsAsync(folder.Path, "update", "--pot", "App.pot", "--po", "da.po");
        var export = await SgxRun.WithRealToolsAsync(folder.Path, "export", "--po", "da.po");
        var deltaPath = folder.GetPath("da.delta.po");
        var exported = File.ReadAllText(deltaPath, Encoding.UTF8);
        var delta = PoReader.Read(exported, true)
            .Translate("Save the current document", "Gem det aktuelle dokument")
            .Translate(null, "Could not reach the server.", true, "Kunne ikke nå serveren.")
            .Translate("{count} file", string.Empty, "{count} filer")
            .Translate("Pause sync", string.Empty)
            .Translate("{file} was removed", "Filen {file} blev fjernet");
        delta.Get("Save the current document").TranslatorComments.Add("Checked");
        delta.HeaderFields.Set("PO-Revision-Date", "2026-12-20 11:00+0100");
        delta.HeaderFields.Set("Last-Translator", "Translator <translator@example.com>");
        File.WriteAllBytes(deltaPath, PoWriter.GetBytes(delta));
        var machine = folder.GetPath("mt/da.delta.po");
        Directory.CreateDirectory(Path.GetDirectoryName(machine)!);
        File.WriteAllBytes(machine, PoWriter.GetBytes(PoReader.Read(exported, true).Translate("Exported {count} rows", "Eksporterede {count} rækker")));
        File.Copy(folder.GetPath("da.delta.json"), folder.GetPath("mt/da.delta.json"));

        var import = await SgxRun.WithRealToolsAsync(folder.Path, "import", "da.delta.po");
        var importMachine = await SgxRun.WithRealToolsAsync(folder.Path, "import", "--po", "da.po", "--machine-translated", "mt/da.delta.po");
        var imported = File.ReadAllBytes(folder.GetPath("da.po"));
        var update = await SgxRun.WithRealToolsAsync(folder.Path, "update", "--pot", "App.pot", "--po", "da.po");
        var stats = await SgxRun.WithRealToolsAsync(folder.Path, "stats", "--check", "--pot", "App.pot", "--po", "da.po");

        normalize.ExitCode.Should().Be(ExitCodes.Success, normalize.All);
        export.ExitCode.Should().Be(ExitCodes.Success, export.All);
        import.ExitCode.Should().Be(ExitCodes.Findings, import.All);
        import.Output.Should().Contain("  partial '{count} file'").And.Contain("  cleared 'Pause sync'").And.Contain("  imported fuzzy 'Could not reach the server.' (still fuzzy in the delta)");
        importMachine.ExitCode.Should().Be(ExitCodes.Success, importMachine.All);
        importMachine.Output.Should().Contain("  imported fuzzy 'Exported {count} rows' (machine-translated)");
        var po = PoReader.ReadFile(folder.GetPath("da.po"));
        po.HeaderFields.Get("Last-Translator").Should().Be("Translator <translator@example.com>");
        po.Get("Could not reach the server.").Should().Match<PoEntry>(x => x.IsFuzzy && x.PreviousId == "Could not connect to the server.");
        po.Get("Exported {count} rows").Should().Match<PoEntry>(x => x.IsFuzzy && x.PreviousId == null);
        update.ExitCode.Should().Be(ExitCodes.Success, update.All);
        update.Output.Should().Contain("Unchanged: " + folder.GetPath("da.po"));
        File.ReadAllBytes(folder.GetPath("da.po")).Should().Equal(imported);
        (await RealGettextTest.MergeDirectly(folder, "da.po", "App.pot")).Should().Equal(imported);
        stats.Output.Should().Contain("msgfmt -c passed");
    }

    private static string CreateTemplate()
    {
        var template = PoReader.Read(DeltaScenario.Header + DeltaScenario.Entries);
        template.Entries.RemoveAll(x => x.IsObsolete);
        foreach (var entry in template.Entries)
        {
            entry.SetFuzzy(false);
            entry.PreviousContext = null;
            entry.PreviousId = null;
            entry.PreviousIdPlural = null;
            for (var index = 0; index < entry.Translations.Count; index++)
            {
                entry.Translations[index] = string.Empty;
            }
        }

        template.Header = PoReader.Read("msgid \"\"\nmsgstr \"\"\n\"POT-Creation-Date: 2026-12-19 10:00+0000\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n").Header;
        return PoWriter.Write(template);
    }
}
