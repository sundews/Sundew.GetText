// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SundewGetTextFindMsgfmtTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.BuildTask.Tests;

using System.IO;
using System.Linq;
using AwesomeAssertions;
using Microsoft.Build.Framework;
using Sundew.GetText.BuildTask.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// SundewGetTextFindMsgfmt: msgfmt in GettextToolsDir, else on PATH, else SGT2003.
/// </summary>
public class SundewGetTextFindMsgfmtTest
{
    private const string ProjectFile = @"C:\Project\Project.csproj";
    private const string How = "On Windows add <PackageReference Include=\"Gettext.Tools\" Version=\"1.0.0\" PrivateAssets=\"all\" />; elsewhere install gettext (apt install gettext, brew install gettext); or set GettextToolsDir to the folder of msgfmt, or SundewGetTextPoCatalogs to None to leave the .po files alone.";

    [Test]
    public void Execute_When_GettextToolsDirHasMsgfmt_Then_ItIsFound()
    {
        using var folder = new TestFolder();
        var msgfmt = folder.Write(@"tools\msgfmt.exe", string.Empty);
        folder.Write(@"path\msgfmt.exe", string.Empty);
        var (task, engine) = Create(folder.GetPath("tools"), folder.GetPath("path"));

        var result = task.Execute();

        result.Should().BeTrue();
        task.Msgfmt.Should().Be(msgfmt);
        engine.Errors.Should().BeEmpty();
        engine.Warnings.Should().BeEmpty();
    }

    [Test]
    public void Execute_When_TheRealGettextToolsDirIsGiven_Then_ItsMsgfmtIsFound()
    {
        var (task, engine) = Create(TestFolder.GettextToolsDir, string.Empty);

        var result = task.Execute();

        result.Should().BeTrue();
        task.Msgfmt.Should().Be(TestFolder.Msgfmt);
        engine.Errors.Should().BeEmpty();
    }

    [Test]
    public void Execute_When_GettextToolsDirDoesNotExist_Then_SGT2003IsReportedAtTheProject()
    {
        using var folder = new TestFolder();
        folder.Write(@"path\msgfmt.exe", string.Empty);
        var missing = folder.GetPath("missing");
        var (task, engine) = Create(missing, folder.GetPath("path"));

        var result = task.Execute();

        result.Should().BeFalse();
        task.Msgfmt.Should().BeNull();
        var error = engine.Errors.Should().ContainSingle().Subject;
        error.Code.Should().Be("SGT2003");
        error.File.Should().Be(ProjectFile);
        error.LineNumber.Should().Be(0);
        error.Message.Should().Be("msgfmt (GNU gettext) compiles the .po catalogs of this project, but GettextToolsDir is '" + missing + "', which does not exist. " + How);
    }

    [Test]
    public void Execute_When_GettextToolsDirHasNoMsgfmt_Then_PathIsSearched()
    {
        using var folder = new TestFolder();
        Directory.CreateDirectory(folder.GetPath("tools"));
        var msgfmt = folder.Write(@"path\msgfmt.exe", string.Empty);
        var (task, engine) = Create(folder.GetPath("tools"), folder.GetPath("empty") + Path.PathSeparator + folder.GetPath("path"));

        var result = task.Execute();

        result.Should().BeTrue();
        task.Msgfmt.Should().Be(msgfmt);
        engine.Errors.Should().BeEmpty();
        var message = engine.Messages.Should().ContainSingle().Subject;
        message.Importance.Should().Be(MessageImportance.Normal);
        message.Message.Should().Be("Sundew.GetText: GettextToolsDir '" + folder.GetPath("tools") + "' has no msgfmt.exe for this OS; msgfmt is looked for on PATH.");
    }

    [Test]
    public void Execute_When_GettextToolsDirIsNotSet_Then_TheFirstMsgfmtOnPathIsFound()
    {
        using var folder = new TestFolder();
        var first = folder.Write(@"first\msgfmt.exe", string.Empty);
        folder.Write(@"second\msgfmt.exe", string.Empty);
        var (task, engine) = Create(null, folder.GetPath("first") + Path.PathSeparator + folder.GetPath("second"));

        var result = task.Execute();

        result.Should().BeTrue();
        task.Msgfmt.Should().Be(first);
        engine.Errors.Should().BeEmpty();
        engine.Messages.Should().BeEmpty();
    }

    [Test]
    public void Execute_When_PathHasEmptyQuotedAndInvalidEntries_Then_TheyAreSkippedOrUnquoted()
    {
        using var folder = new TestFolder();
        var msgfmt = folder.Write(@"quoted folder\msgfmt.exe", string.Empty);
        var path = string.Join(Path.PathSeparator.ToString(), string.Empty, "   ", "in|valid<>", " \"" + folder.GetPath("quoted folder") + "\" ");
        var (task, engine) = Create(string.Empty, path);

        var result = task.Execute();

        result.Should().BeTrue();
        task.Msgfmt.Should().Be(msgfmt);
        engine.Errors.Should().BeEmpty();
    }

    [Test]
    public void Execute_When_GettextToolsDirIsNotSetAndPathHasNoMsgfmt_Then_SGT2003SaysPath()
    {
        using var folder = new TestFolder();
        var (task, engine) = Create(null, folder.Path);

        var result = task.Execute();

        result.Should().BeFalse();
        task.Msgfmt.Should().BeNull();
        var error = engine.Errors.Should().ContainSingle().Subject;
        error.Code.Should().Be("SGT2003");
        error.File.Should().Be(ProjectFile);
        error.Message.Should().Be("msgfmt (GNU gettext) compiles the .po catalogs of this project, but it was not found on PATH (GettextToolsDir is not set). " + How);
    }

    [Test]
    public void Execute_When_NeitherGettextToolsDirNorPathHasMsgfmt_Then_SGT2003SaysBoth()
    {
        using var folder = new TestFolder();
        Directory.CreateDirectory(folder.GetPath("tools"));
        var (task, engine) = Create(folder.GetPath("tools"), folder.Path);

        var result = task.Execute();

        result.Should().BeFalse();
        var error = engine.Errors.Should().ContainSingle().Subject;
        error.Code.Should().Be("SGT2003");
        error.Message.Should().Be("msgfmt (GNU gettext) compiles the .po catalogs of this project, but it was not found in GettextToolsDir '" + folder.GetPath("tools") + "' or on PATH. " + How);
        engine.Messages.Select(x => x.Message).Should().ContainSingle().Which.Should().Contain("has no msgfmt.exe for this OS");
    }

    private static (SundewGetTextFindMsgfmt Task, TestBuildEngine Engine) Create(string? gettextToolsDir, string searchPath)
    {
        var engine = new TestBuildEngine();
        var task = new SundewGetTextFindMsgfmt { BuildEngine = engine, GettextToolsDir = gettextToolsDir, ProjectFile = ProjectFile, SearchPath = searchPath };
        return (task, engine);
    }
}
