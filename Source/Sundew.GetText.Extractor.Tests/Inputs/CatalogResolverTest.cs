// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogResolverTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Inputs;

using System;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Inputs;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Which templates and .po files the verbs after extract work on (U7).
/// </summary>
public class CatalogResolverTest
{
    [Test]
    public async Task FindPoFiles_When_EveryLayoutIsUsed_Then_AllAreFoundAndDeltasAndRejectsAreNot()
    {
        using var folder = new TempFolder();
        var pot = folder.Write("Catalogs/App.pot", string.Empty);
        folder.Write("Catalogs/da.po", string.Empty);
        folder.Write("Catalogs/da.delta.po", string.Empty);
        folder.Write("Catalogs/da.delta.rej.po", string.Empty);
        folder.Write("Catalogs/de/App.po", string.Empty);
        folder.Write("Catalogs/fr/LC_MESSAGES/App.po", string.Empty);
        folder.Write("Catalogs/sv/Other.po", string.Empty);

        var all = CatalogResolver.FindPoFiles(pot, true);
        var below = CatalogResolver.FindPoFiles(pot, false);

        all.Should().Equal(new[] { "Catalogs/da.po", "Catalogs/de/App.po", "Catalogs/fr/LC_MESSAGES/App.po" }.Select(folder.GetPath).OrderBy(x => x, StringComparer.Ordinal));
        below.Should().Equal(new[] { "Catalogs/de/App.po", "Catalogs/fr/LC_MESSAGES/App.po" }.Select(folder.GetPath).OrderBy(x => x, StringComparer.Ordinal));
        await Task.CompletedTask;
    }

    [Test]
    [Arguments("Catalogs/da.po", "Catalogs/App.pot")]
    [Arguments("Catalogs/de/App.po", "Catalogs/App.pot")]
    [Arguments("Catalogs/fr/LC_MESSAGES/App.po", "Catalogs/App.pot")]
    public async Task FindTemplate_When_APoIsInAKnownLayout_Then_ItsTemplateIsFound(string po, string pot)
    {
        using var folder = new TempFolder();
        folder.Write("Catalogs/App.pot", string.Empty);
        var path = folder.Write(po, string.Empty);

        CatalogResolver.FindTemplate(path).Should().Be(folder.GetPath(pot));
        await Task.CompletedTask;
    }

    [Test]
    public async Task FindTemplate_When_TwoTemplatesAreBeside_Then_NoneIsChosen()
    {
        using var folder = new TempFolder();
        folder.Write("Catalogs/App.pot", string.Empty);
        folder.Write("Catalogs/Shared.pot", string.Empty);

        CatalogResolver.FindTemplate(folder.Write("Catalogs/da.po", string.Empty)).Should().BeNull();
        await Task.CompletedTask;
    }

    [Test]
    public async Task Resolve_When_ATemplateIsAnInput_Then_ItsPoFilesFollowIt()
    {
        using var folder = new TempFolder();
        folder.Write("Catalogs/App.pot", string.Empty);
        folder.Write("Catalogs/da.po", string.Empty);
        var environment = new SgxEnvironment { CurrentDirectory = folder.Path };

        var catalogs = CatalogResolver.Resolve(new[] { "Catalogs/App.pot", "Catalogs/da.po" }, null, Array.Empty<string>(), Array.Empty<string>(), environment);

        catalogs.Single().Should().BeEquivalentTo(new { PotPath = folder.GetPath("Catalogs/App.pot"), PotSource = TemplateSource.Input, PoPaths = new[] { folder.GetPath("Catalogs/da.po") } });
        await Task.CompletedTask;
    }
}
