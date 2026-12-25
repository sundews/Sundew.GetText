// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NamedHolesTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Internal;

using System.Collections.Generic;
using AwesomeAssertions;
using Sundew.GetText.Internal;
using TUnit.Core;

/// <summary>
/// The scanner that reads the names of a named msgid and converts a translation to an indexed composite format (named msgids at run time).
/// </summary>
public class NamedHolesTest
{
    [Test]
    [Arguments("{done} of {total} files", null, "{total} filer, {done} færdige", "{1} filer, {0} færdige")]
    [Arguments("{done} of {total} files", null, "{done} of {total} files", "{0} of {1} files")]
    [Arguments("{done} of {total} files", null, "{total} filer", "{1} filer")]
    [Arguments("{{x}} {name}", null, "{name} {{y}}", "{0} {{y}}")]
    [Arguments("{{{name}}}", null, "{{{name}}}", "{{{0}}}")]
    [Arguments("{a} and {a} and {b}", null, "{b}: {a}, {a}", "{1}: {0}, {0}")]
    [Arguments("One file", "{n} files in {dir}", "{n} filer i {dir}", "{0} filer i {1}")]
    [Arguments("One file", "{n} files in {dir}", "Én fil i {dir}", "Én fil i {1}")]
    [Arguments("One file in {dir}", "{n} files", "Én fil i {dir}", "Én fil i {1}")]
    [Arguments("{name} has one file", "{name} has {count} files", "{count} filer hos {name}", "{1} filer hos {0}")]
    [Arguments("{count} of {1}", null, "{1} af {count}", "{1} af {0}")]
    [Arguments("{done} of {total} files", null, "{1} filer, {0} færdige", "{1} filer, {0} færdige")]
    [Arguments("{size} MB", null, "{size:N1} MB", "{0:N1} MB")]
    [Arguments("{size} MB", null, "{size,5} MB", "{0,5} MB")]
    [Arguments("{size} MB", null, "{size,5:N2} MB", "{0,5:N2} MB")]
    [Arguments("{size} MB", null, "{size:} MB", "{0:} MB")]
    [Arguments("{files.Count} files", null, "{files.Count} filer", "{0} filer")]
    [Arguments("{1} of {0}", null, "{0} af {1}", "{0} af {1}")]
    [Arguments("{0:N2} MB", null, "{0:N2} MB", "{0:N2} MB")]
    [Arguments("{0} MB", null, "{0,8:N1} MB", "{0,8:N1} MB")]
    public void TryConvert_When_TheTextFitsTheArguments_Then_ItIsIndexed(string msgId, string? pluralMsgId, string text, string expected)
    {
        var names = new List<string>();
        var layout = NamedHoles.GetArgumentNames(msgId, pluralMsgId, names);

        NamedHoles.TryConvert(text, names, null, layout == NamedLayout.Numbered).Should().Be(expected);
    }

    [Test]
    [Arguments("{done} of {total} files", "{totl} filer")]
    [Arguments("{done} of {total} files", "{2} filer")]
    [Arguments("{done} of {total} files", "{total} filer}")]
    [Arguments("{done} of {total} files", "{total filer")]
    [Arguments("{done} of {total} files", "{} filer")]
    [Arguments("{done} of {total} files", "{ total } filer")]
    [Arguments("{done} of {total} files", "{Total} filer")]
    [Arguments("{name}", "{name!r}")]
    [Arguments("{name}", "{{name}")]
    [Arguments("{name}", "{name}}}}")]
    [Arguments("{0} files", "{files} filer")]
    [Arguments("{0} files", "{1} filer")]
    public void TryConvert_When_TheTextDoesNotFitTheArguments_Then_ItIsRejected(string msgId, string text)
    {
        var names = new List<string>();
        var layout = NamedHoles.GetArgumentNames(msgId, null, names);

        NamedHoles.TryConvert(text, names, null, layout == NamedLayout.Numbered).Should().BeNull();
    }

    [Test]
    public void TryConvert_When_TheCodeHasAlignmentAndFormat_Then_EachAppliesWhereTheTranslationWritesNone()
    {
        var names = new[] { "done", "total" };
        var suffixes = new[] { string.Empty, ",6:N0" };

        NamedHoles.TryConvert("{total:N1} filer, {done,-3} færdige", names, suffixes, false).Should().Be("{1,6:N1} filer, {0,-3} færdige");
        NamedHoles.TryConvert("{total,0} filer, {total:} i alt, {total,2:D}", names, suffixes, false).Should().Be("{1,0:N0} filer, {1,6:} i alt, {1,2:D}");
        NamedHoles.TryConvert("{total} filer, {1}", names, suffixes, false).Should().Be("{1,6:N0} filer, {1,6:N0}");
        NamedHoles.TryConvert("{total:a,b:c}", names, suffixes, false).Should().Be("{1,6:a,b:c}");
    }

    [Test]
    [Arguments(false, "{done} af {total}", "{0:N1} af {1,4}")]
    [Arguments(false, "{done,9:N3} af {total:D2}", "{0:N1} af {1,4}")]
    [Arguments(true, "{0,9:N3} af {1:D2}", "{0:N1} af {1,4}")]
    [Arguments(false, "{done:N3} af {totl}", null)]
    [Arguments(true, "{0:N3} af {2}", null)]
    public void TryConvertWithCodeFormats_When_TheTextWritesOthers_Then_TheyAreDropped(bool numbered, string text, string? expected)
    {
        var names = numbered ? new[] { "0", "1" } : new[] { "done", "total" };

        NamedHoles.TryConvertWithCodeFormats(text, names, new[] { ":N1", ",4" }, numbered).Should().Be(expected);
    }

    [Test]
    public void TryConvert_When_TheMsgidIsNumbered_Then_TheCodesFillInTheSameWay()
    {
        var names = new[] { "0", "1" };
        var suffixes = new[] { ":N1", ",4" };

        NamedHoles.TryConvert("{1} af {0}", names, suffixes, true).Should().Be("{1,4} af {0:N1}");
        NamedHoles.TryConvert("{1:D2} af {0:N3}", names, suffixes, true).Should().Be("{1,4:D2} af {0:N3}");
    }

    [Test]
    [Arguments("{0} af {2} ({1:D2})", false, "{0:N1} af {2} ({1,4:D2})")]
    [Arguments("{0} af {2:N3}", true, "{0:N1} af {2}")]
    [Arguments("{0} af {total}", false, null)]
    [Arguments("{0} af {1", false, null)]
    public void TryConvertNumbered_When_TheTextHasANumberMore_Then_ItHasNoFormatOfTheCode(string text, bool useCodeFormatsOnly, string? expected)
    {
        NamedHoles.TryConvertNumbered(text, new[] { ":N1", ",4" }, useCodeFormatsOnly).Should().Be(expected);
    }

    [Test]
    [Arguments("Åbn")]
    [Arguments("{1} filer, {0} færdige")]
    [Arguments("{{literal}} {0}")]
    public void TryConvert_When_NothingChanges_Then_TheTextItselfIsReturned(string text)
    {
        NamedHoles.TryConvert(text, new[] { "done", "total" }, null, false).Should().BeSameAs(text);
    }

    [Test]
    [Arguments("{done} of {total} files", null, "Named", new[] { "done", "total" })]
    [Arguments("{a} and {a} and {b}", null, "Named", new[] { "a", "b" })]
    [Arguments("One file in {dir}", "{n} files", "Named", new[] { "n", "dir" })]
    [Arguments("{name} has one file", "{name} has {count} files", "Named", new[] { "name", "count" })]
    [Arguments("{count} of {1}", null, "Named", new[] { "count", "1" })]
    [Arguments("{1} of {0}", null, "Numbered", new[] { "1", "0" })]
    [Arguments("{0:N2} MB", null, "Numbered", new[] { "0" })]
    [Arguments("Open", null, "Numbered", new string[0])]
    [Arguments("{name} {0}", null, "Misplaced", new[] { "name", "0" })]
    [Arguments("{name} {0 }", null, "Misplaced", new[] { "name", "0 " })]
    [Arguments("{0} {01} {name}", null, "Named", new[] { "0", "01", "name" })]
    [Arguments("{name", null, "Malformed", new string[0])]
    public void GetArgumentNames_When_Read_Then_TheNamesArePluralFirstInOrderOfFirstAppearance(string msgId, string? pluralMsgId, string expectedLayout, string[] expectedNames)
    {
        var names = new List<string>();

        var layout = NamedHoles.GetArgumentNames(msgId, pluralMsgId, names);

        layout.ToString().Should().Be(expectedLayout);
        if (layout != NamedLayout.Malformed)
        {
            names.Should().Equal(expectedNames);
        }
    }

    [Test]
    [Arguments(new[] { "name", "0" }, 1)]
    [Arguments(new[] { "name", "0 " }, 1)]
    [Arguments(new[] { "0", "01", "name", "2" }, 3)]
    [Arguments(new[] { "0", "01", "name" }, -1)]
    [Arguments(new[] { "name", "total" }, -1)]
    public void FindMisplaced_When_ANumberIsNotItsPlace_Then_ItsPlaceIsReturned(string[] names, int expected)
    {
        NamedHoles.FindMisplaced(names).Should().Be(expected);
    }
}
