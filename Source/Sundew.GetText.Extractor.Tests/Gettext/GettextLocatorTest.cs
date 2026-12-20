// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GettextLocatorTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Gettext;

using System.Collections.Generic;
using System.IO;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Gettext;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// sgx finds msgmerge and msgfmt in the folder of <c>--gettext</c>, then in the newest Gettext.Tools package (Windows), then on PATH (7.1).
/// </summary>
public class GettextLocatorTest
{
    [Test]
    public void Locate_When_ExplicitFolderHasTheTools_Then_ItWins()
    {
        using var folder = new TempFolder();
        var explicitFolder = AddTools(folder, "explicit", ".exe");
        AddTools(folder, "packages/gettext.tools/1.0.0/tools/bin", ".exe");

        var tools = GettextLocator.Locate(explicitFolder, Environment(folder, true), out _);

        tools!.Folder.Should().Be(explicitFolder);
    }

    [Test]
    public void Locate_When_ExplicitFolderLacksTheTools_Then_NothingElseIsSearched()
    {
        using var folder = new TempFolder();
        var empty = folder.GetPath("empty");
        Directory.CreateDirectory(empty);
        AddTools(folder, "packages/gettext.tools/1.0.0/tools/bin", ".exe");

        var tools = GettextLocator.Locate(empty, Environment(folder, true), out var searched);
        var missing = GettextLocator.Locate(folder.GetPath("missing"), Environment(folder, true), out var searchedMissing);

        tools.Should().BeNull();
        missing.Should().BeNull();
        searched.Should().Contain("--gettext " + empty).And.Contain("no msgmerge.exe and msgfmt.exe there").And.Contain("not searched");
        searchedMissing.Should().Contain("no such folder");
    }

    [Test]
    public void Locate_When_SeveralPackageVersions_Then_TheNewestStableIsUsed()
    {
        using var folder = new TempFolder();
        AddTools(folder, "packages/gettext.tools/1.0.0/tools/bin", ".exe");
        AddTools(folder, "packages/gettext.tools/1.9.0/tools/bin", ".exe");
        var newest = AddTools(folder, "packages/gettext.tools/1.10.0/tools/bin", ".exe");
        AddTools(folder, "packages/gettext.tools/1.10.0-beta/tools/bin", ".exe");

        var tools = GettextLocator.Locate(null, Environment(folder, true), out _);

        tools!.Folder.Should().Be(newest);
        tools.GetPath("msgmerge").Should().Be(Path.Combine(newest, "msgmerge.exe"));
    }

    [Test]
    public void Locate_When_NotOnWindows_Then_ThePackageFolderIsSkippedAndPathIsUsed()
    {
        using var folder = new TempFolder();
        AddTools(folder, "packages/gettext.tools/1.0.0/tools/bin", string.Empty);
        var onPath = AddTools(folder, "usr/bin", string.Empty);

        var tools = GettextLocator.Locate(null, Environment(folder, false, onPath), out _);

        tools!.Folder.Should().Be(onPath);
        tools.ExecutableSuffix.Should().BeEmpty();
    }

    [Test]
    public void Locate_When_NothingIsFound_Then_TheMessageSaysWhatWasSearched()
    {
        using var folder = new TempFolder();

        var tools = GettextLocator.Locate(null, Environment(folder, true), out var searched);

        tools.Should().BeNull();
        var message = GettextLocator.GetNotFoundMessage("update", searched);
        message.Should().StartWith("sgx update needs GNU gettext (msgmerge and msgfmt), which was not found.");
        message.Should().Contain("Gettext.Tools").And.Contain("--gettext").And.Contain(Path.Combine(folder.Path, "packages", "gettext.tools"));
    }

    [Test]
    [Arguments("1.0.0", "1.9.0", -1)]
    [Arguments("1.10.0", "1.9.0", 1)]
    [Arguments("1.0.0-beta", "1.0.0", -1)]
    [Arguments("1.0.0-alpha", "1.0.0-beta", -1)]
    [Arguments("1.0", "1.0.0", 0)]
    public void CompareVersions_When_Compared_Then_NuGetOrderIsUsed(string left, string right, int expected)
    {
        int.Sign(GettextLocator.CompareVersions(left, right)).Should().Be(expected);
    }

    [Test]
    public void Environment_When_ToolRuns_Then_LocaleIsCAndLanguageIsRemoved()
    {
        GettextTools.Environment.Should().BeEquivalentTo(new Dictionary<string, string?> { ["LC_ALL"] = "C", ["LANGUAGE"] = null });
    }

    private static string AddTools(TempFolder folder, string relativePath, string suffix)
    {
        folder.Write(relativePath + "/msgmerge" + suffix, string.Empty);
        folder.Write(relativePath + "/msgfmt" + suffix, string.Empty);
        return folder.GetPath(relativePath);
    }

    private static SgxEnvironment Environment(TempFolder folder, bool isWindows, string? path = null)
    {
        var variables = new Dictionary<string, string?>
        {
            ["NUGET_PACKAGES"] = folder.GetPath("packages"),
            ["PATH"] = path,
        };
        return new SgxEnvironment
        {
            CurrentDirectory = folder.Path,
            IsWindows = isWindows,
            GetVariable = x => variables.TryGetValue(x, out var value) ? value : null,
        };
    }
}
