// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AddEndToEndTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.EndToEnd;

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.CommandLine;
using Sundew.GetText.Extractor.Po;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// <c>sgx add</c> between the other verbs with GNU gettext's real tools: the new files pass <c>msgfmt -c</c> and are what msgmerge would
/// write, and the run time finds the translations made in them.
/// </summary>
public class AddEndToEndTest
{
    private static readonly string[] Languages = { "da", "ar", "pt-BR", "zh-Hans" };

    [Test]
    [RequiresGettext]
    public async Task Add_When_AProjectIsExtracted_Then_TheLanguagesPassTheCheckAreInStepAndLoad()
    {
        using var folder = new TempFolder();
        folder.Write("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup><ProjectReference Include="..\Sundew.GetText\Sundew.GetText.csproj" /></ItemGroup>
            </Project>
            """);
        folder.Write("App/Code.cs", """
            using Sundew.GetText;

            public static class Code
            {
                public static object[] Run(string name, int count) => new object[]
                {
                    // Translators: the toolbar
                    Texts.L("Open"),
                    Texts.LC("Menu", "Open"),
                    Texts.L($"The document was saved as {name}, a name that is long enough to make gettext wrap the line of the entry"),
                    Texts.LN($"{count} file", $"{count} files", count),
                    Texts.LN("Only one", "Many", count),
                };
            }
            """);

        var extract = await Sgx(folder, "extract", "App");
        var add = await Sgx(folder, "add", "--input", "App", "da", "ar", "pt-BR", "zh-Hans");
        var update = await Sgx(folder, "update", "--check", "App");
        var stats = await Sgx(folder, "stats", "--check", "App");

        extract.ExitCode.Should().Be(ExitCodes.Success, extract.All);
        add.ExitCode.Should().Be(ExitCodes.Success, add.All);
        update.ExitCode.Should().Be(ExitCodes.Success, update.All);
        stats.ExitCode.Should().Be(ExitCodes.Success, stats.All);
        stats.Error.Should().BeEmpty();
        stats.Output.Should().NotContain("FAILED");
        foreach (var language in Languages)
        {
            var po = folder.GetPath("App/Catalogs/" + language + ".po");
            update.Output.Should().Contain("Unchanged: " + po);
            stats.Output.Should().Contain(po + ": " + PoReader.ReadFile(po).HeaderFields.Get("Language") + ": 0/5 translated");
            (await RealGettextTest.MergeDirectly(folder, "App/Catalogs/" + language + ".po", "App/Catalogs/App.pot")).Should().Equal(File.ReadAllBytes(po));
            Translate(po, language);
        }

        var compile = await Sgx(folder, "compile", "-o", "Locales", "App");

        compile.ExitCode.Should().Be(ExitCodes.Success, compile.All);
        compile.Error.Should().BeEmpty();
        var sources = new Dictionary<string, ICatalogSource> { ["App"] = new FolderCatalogSource(folder.GetPath("Locales")) };
        GetTexts("da", 0).Should().Be("da: Open|da: Many 1");
        GetTexts("ar", 7).Should().Be("ar: Open|ar: Many 3");
        GetTexts("ar", 100).Should().Be("ar: Open|ar: Many 5");
        GetTexts("pt-BR", 0).Should().Be("pt-BR: Open|pt-BR: Many 0");
        GetTexts("zh-Hans", 7).Should().Be("zh-Hans: Open|zh-Hans: Many 0");
        GetTexts("zh-CN", 7).Should().Be("zh-Hans: Open|zh-Hans: Many 0");

        string GetTexts(string culture, int count)
        {
            var manager = new LocalizationManager(CultureInfo.GetCultureInfo(culture), sources);
            return manager.GetString("App", "Open") + "|" + manager.GetPluralString("App", "Only one", "Many", count);
        }
    }

    [Test]
    [RequiresGettext]
    [Arguments("")]
    [Arguments("msgid \"\"\nmsgstr \"\"\n\"Project-Id-Version: PACKAGE VERSION\\n\"\n\"POT-Creation-Date: 2026-12-13 08:00+0000\\n\"\n\"X-Generator: Other\\n\"\n\n")]
    [Arguments("msgid \"\"\nmsgstr \"\"\n\"X-Other: a\\n\"\n\"Plural-Forms: nplurals=INTEGER; plural=EXPRESSION;\\n\"\n\"X-Generator: Other\\n\"\n\"MIME-Version: 1.0\\n\"\n\"Report-Msgid-Bugs-To: \\n\"\n\"Language-Team: LANGUAGE <LL@li.org>\\n\"\n\n")]
    public async Task Add_When_ThePotIsNotFromSgx_Then_UpdateChangesNothing(string header)
    {
        using var folder = new TempFolder();
        folder.Write("tool.pot", header + "#: a.c:1\n#, c-format\nmsgid \"%d file\"\nmsgid_plural \"%d files\"\nmsgstr[0] \"\"\nmsgstr[1] \"\"\n");

        var add = await Sgx(folder, "add", "sr-Latn", "--input", "tool.pot");
        var update = await Sgx(folder, "update", "--check", "tool.pot");
        var stats = await Sgx(folder, "stats", "--check", "tool.pot");

        add.ExitCode.Should().Be(ExitCodes.Success, add.All);
        update.ExitCode.Should().Be(ExitCodes.Success, update.All);
        update.Output.Should().Contain("Unchanged: " + folder.GetPath("sr-Latn.po"));
        stats.ExitCode.Should().Be(ExitCodes.Success, stats.All);
        stats.Output.Should().Contain("sr@latin: 0/1 translated").And.Contain("msgfmt -c passed");
    }

    private static Task<SgxRunResult> Sgx(TempFolder folder, params string[] arguments)
    {
        return SgxRun.WithRealToolsAsync(folder.Path, arguments);
    }

    private static void Translate(string po, string language)
    {
        // Each form of a text without placeholders tells its number; the other texts stay untranslated.
        var file = PoReader.ReadFile(po);
        foreach (var entry in file.Entries.Where(x => x.Context is null && x.Id is "Open" or "Only one"))
        {
            for (var form = 0; form < entry.Translations.Count; form++)
            {
                entry.Translations[form] = language + ": " + (entry.IsPlural ? entry.IdPlural + " " + form.ToString(CultureInfo.InvariantCulture) : entry.Id);
            }
        }

        File.WriteAllBytes(po, PoWriter.GetBytes(file));
    }
}
