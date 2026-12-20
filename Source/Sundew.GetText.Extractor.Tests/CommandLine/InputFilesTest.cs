// --------------------------------------------------------------------------------------------------------------------
// <copyright file="InputFilesTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.CommandLine;

using System.IO;
using System.Linq;
using System.Text;
using AwesomeAssertions;
using Sundew.GetText.Extractor.CommandLine;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Files are compared as text (a byte order mark and CR LF from a checkout do not count), keep their line ends when written, are written
/// through a temporary file, and a failed write is an input error.
/// </summary>
public class InputFilesTest
{
    [Test]
    [Arguments("a\nb\n", "a\nb\n", true)]
    [Arguments("a\r\nb\r\n", "a\nb\n", true)]
    [Arguments("\uFEFFa\r\nb\r\n", "a\nb\n", true)]
    [Arguments("a\r\nb\r\n", "a\nc\n", false)]
    [Arguments("a\rb\n", "a\nb\n", false)]
    public void IsSameText_When_FilesAreCompared_Then_OnlyTheTextCounts(string existing, string text, bool expected)
    {
        InputFiles.IsSameText(Encoding.UTF8.GetBytes(existing), Encoding.UTF8.GetBytes(text)).Should().Be(expected);
    }

    [Test]
    [Arguments("x\r\n", "a\nb\n", "a\r\nb\r\n")]
    [Arguments("\uFEFFx\r\n", "a\n", "\uFEFFa\r\n")]
    [Arguments("x\n", "a\nb\n", "a\nb\n")]
    [Arguments(null, "a\n", "a\n")]
    public void MatchLineEnds_When_AFileExists_Then_ItsLineEndsAreKept(string? existing, string text, string expected)
    {
        var bytes = InputFiles.MatchLineEnds(Encoding.UTF8.GetBytes(text), existing is null ? null : Encoding.UTF8.GetBytes(existing));

        Encoding.UTF8.GetString(bytes).Should().Be(expected);
    }

    [Test]
    public void Write_When_AFileIsReplaced_Then_NoTemporaryFileIsLeft()
    {
        using var folder = new TempFolder();
        folder.Write("da.po", "old");

        InputFiles.Write(folder.GetPath("da.po"), Encoding.UTF8.GetBytes("new"));

        File.ReadAllText(folder.GetPath("da.po")).Should().Be("new");
        Directory.GetFiles(folder.Path).Select(Path.GetFileName).Should().Equal("da.po");
    }

    [Test]
    public void Write_When_TheFileIsReadOnly_Then_AnInputErrorNamesIt()
    {
        using var folder = new TempFolder();
        folder.Write("da.mo", "old");
        var path = folder.GetPath("da.mo");
        File.SetAttributes(path, FileAttributes.ReadOnly);
        try
        {
            var act = () => InputFiles.Write(path, new byte[] { 1 });

            act.Should().Throw<SgxInputException>().Which.Message.Should().Contain("cannot write " + path);
            File.ReadAllText(path).Should().Be("old");
            Directory.GetFiles(folder.Path).Should().HaveCount(1);
        }
        finally
        {
            File.SetAttributes(path, FileAttributes.Normal);
        }
    }
}
