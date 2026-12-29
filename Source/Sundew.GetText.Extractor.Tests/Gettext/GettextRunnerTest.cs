// --------------------------------------------------------------------------------------------------------------------
// <copyright file="GettextRunnerTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Gettext;

using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Gettext;
using TUnit.Core;

/// <summary>
/// The lines msgmerge and msgfmt print, mapped back to the real file names.
/// </summary>
public class GettextRunnerTest
{
    private const string Po = @"D:\work\Catalogs\da.po";
    private const string Pot = @"D:\work\Catalogs\App.pot";
    private const string Tool = @"C:\tools\bin\msgfmt.exe";

    [Test]
    public async Task MapMessages_When_ToolsPrintLocatedLines_Then_TheyAreInTheMSBuildFormWithTheRealFiles()
    {
        var text = "in.po:4: warning: header field 'Last-Translator' missing in header\r\n"
            + "in.po:23: a format specification for argument 'a' doesn't exist in 'msgstr'\n"
            + "in.pot:7: duplicate message definition...\n"
            + Tool + ": found 2 fatal errors\n"
            + "4 translated messages, 1 fuzzy translation.\n"
            + "msgfmt.exe: error while opening \"in.po\" for reading\n";

        var messages = GettextRunner.MapMessages("msgfmt", Tool, text, Po, Pot, 1);

        messages.Select(x => (x.Kind, x.Text)).Should().Equal(
            (GettextMessageKind.Warning, Po + "(4): warning msgfmt: header field 'Last-Translator' missing in header"),
            (GettextMessageKind.Error, Po + "(23): error msgfmt: a format specification for argument 'a' doesn't exist in 'msgstr'"),
            (GettextMessageKind.Error, Pot + "(7): error msgfmt: duplicate message definition..."),
            (GettextMessageKind.Error, "msgfmt: found 2 fatal errors"),
            (GettextMessageKind.Statistics, "4 translated messages, 1 fuzzy translation."),
            (GettextMessageKind.Error, "msgfmt: error while opening \"" + Po + "\" for reading"));
        await Task.CompletedTask;
    }

    [Test]
    public async Task MapMessages_When_TheToolSucceeded_Then_UnlocatedLinesAreWarnings()
    {
        var messages = GettextRunner.MapMessages("msgmerge", Tool, "something odd happened\n\n", Po, Pot, 0);

        messages.Single().Kind.Should().Be(GettextMessageKind.Warning);
        await Task.CompletedTask;
    }

    [Test]
    public async Task Arguments_When_Read_Then_TheyAreTheFixedOnes()
    {
        GettextRunner.MergeArguments.Should().Equal("--quiet", "--previous", "--force-po", "-o", "out.po", "in.po", "in.pot");
        GettextRunner.CompileArguments.Should().Equal("-c", "--statistics", "-o", "out.mo", "in.po");
        GettextTools.Environment.Should().Contain("LC_ALL", "C");
        await Task.CompletedTask;
    }
}
