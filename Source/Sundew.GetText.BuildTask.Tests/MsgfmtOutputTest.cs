// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MsgfmtOutputTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.BuildTask.Tests;

using AwesomeAssertions;
using TUnit.Core;

/// <summary>
/// How msgfmt's stderr lines become errors, warnings and other lines.
/// </summary>
public class MsgfmtOutputTest
{
    [Test]
    public void Parse_When_ALineHasALineNumberAndAColumn_Then_ItIsAnErrorAtTheLine()
    {
        var result = MsgfmtOutput.Parse(["<stdin>:12:7: invalid multibyte sequence"]);

        result.Errors.Should().Equal(new MsgfmtMessage(12, "invalid multibyte sequence"));
        result.Warnings.Should().BeEmpty();
        result.Unlocated.Should().BeEmpty();
    }

    [Test]
    public void Parse_When_ALineIsAWarning_Then_ItIsAWarningAtTheLine()
    {
        var result = MsgfmtOutput.Parse(["<stdin>:2: warning: header field 'Language' missing in header"]);

        result.Warnings.Should().Equal(new MsgfmtMessage(2, "warning: header field 'Language' missing in header"));
        result.Errors.Should().BeEmpty();
    }

    [Test]
    public void Parse_When_AnErrorIsSplitOverTwoLines_Then_ItIsOneErrorAtTheLaterLine()
    {
        var result = MsgfmtOutput.Parse(["<stdin>:2: nplurals = 3...", "<stdin>:9: ...but some messages have only 2 plural forms", "<stdin>:14: duplicate message definition..."]);

        result.Errors.Should().Equal(
            new MsgfmtMessage(9, "nplurals = 3... ...but some messages have only 2 plural forms (see also line 2)"),
            new MsgfmtMessage(14, "duplicate message definition..."));
    }

    [Test]
    public void Parse_When_TheSecondPartComesFirst_Then_TheErrorIsStillAtTheLaterLine()
    {
        var result = MsgfmtOutput.Parse(["<stdin>:20: duplicate message definition...", "<stdin>:8: ...this is the location of the first definition"]);

        result.Errors.Should().Equal(new MsgfmtMessage(20, "duplicate message definition... ...this is the location of the first definition (see also line 8)"));
    }

    [Test]
    public void Parse_When_LinesHaveNoLineNumber_Then_TheToolNameAndStdinAreRemovedAndTheFatalErrorCountIsLeftOut()
    {
        var result = MsgfmtOutput.Parse(
        [
            @"C:\Tools\Gettext\msgfmt.exe: <stdin>: warning: PO file header missing or invalid",
            "                                       warning: charset conversion will not work",
            "/usr/bin/msgfmt: found 2 fatal errors",
            "msgfmt: some other remark",
            string.Empty,
        ]);

        result.Unlocated.Should().Equal("warning: PO file header missing or invalid", "warning: charset conversion will not work", "some other remark");
        result.Errors.Should().BeEmpty();
        result.Warnings.Should().BeEmpty();
    }

    [Test]
    public void Parse_When_AStdinLineHasNoNumber_Then_ItIsUnlocated()
    {
        var result = MsgfmtOutput.Parse(["<stdin>:abc: not a line", "<stdin>: no line"]);

        result.Errors.Should().BeEmpty();
        result.Unlocated.Should().Equal("<stdin>:abc: not a line", "no line");
    }
}
