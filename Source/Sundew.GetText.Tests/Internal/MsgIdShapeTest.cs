// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MsgIdShapeTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Internal;

using System;
using System.Collections.Generic;
using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.Internal;
using TUnit.Core;

/// <summary>
/// The named msgid of the C# shorthand, computed at run time from what the compiler passes to <see cref="LocalizeFormat"/> (named msgids
/// at run time): every case of the rule, checked against the scanner that reads the names back from the msgid.
/// </summary>
public class MsgIdShapeTest
{
    private readonly int total = 7;
    private readonly double ratio = 0.5;

    [Test]
    public void MsgId_When_TheHolesAreNamePaths_Then_TheyAreNamedByThem()
    {
        var done = 2;
        var files = new List<int> { 1, 2 };
        List<int>? maybe = files;
        var @event = "e";
        long count = 3;
        string? name = "Kim";

        Check($"{done} of {this.total} files", "{done} of {total} files", "{0} of {1} files", "done", "total");
        Check($"{files.Count} files", "{files.Count} files", "{0} files", "files.Count");
        Check($"{maybe?.Count} files", "{maybe.Count} files", "{0} files", "maybe.Count");
        Check($"{@event}!", "{event}!", "{0}!", "event");
        Check($"{(int)count} files", "{count} files", "{0} files", "count");
        Check($"{name!} has one", "{name} has one", "{0} has one", "name");
        Check($"{checked(done)} and {unchecked(done)}", "{done} and {done}", "{0} and {0}", "done");
        Check(
            $"{files
                .Count} files",
            "{files.Count} files",
            "{0} files",
            "files.Count");
    }

    [Test]
    public void MsgId_When_AHoleHasAlignmentOrFormat_Then_TheyStayInTheIndexedFormatOnly()
    {
        var size = 1.5;
        var date = new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Unspecified);

        Check($"{size,10:N1} MB", "{size} MB", "{0,10:N1} MB", "size");
        Check($"{size,-5} MB on {date:yyyy-MM-dd}", "{size} MB on {date}", "{0,-5} MB on {1:yyyy-MM-dd}", "size", "date");
    }

    [Test]
    public void MsgId_When_AnExpressionIsNotANamePath_Then_ItIsNamedByItsArgumentIndex()
    {
        var a = 1;
        var b = 2;
        var items = new[] { 4, 5 };
        object x = "x";
        var done = 3;

        Check($"{GetCount()} and {a + b} and {items[0]} and {1}", "{0} and {1} and {2} and {3}", "{0} and {1} and {2} and {3}", "0", "1", "2", "3");
        Check($"{(object)x}", "{0}", "{0}", "0");
        Check($"{done} of {GetCount()}", "{done} of {1}", "{0} of {1}", "done", "1");
        Check($"{x.ToString()} {"literal"}", "{0} {1}", "{0} {1}", "0", "1");
    }

    [Test]
    public void MsgId_When_TheSameNamePathIsWrittenTwice_Then_ItIsOneArgument()
    {
        var done = 1;

        Check($"{done} and {done}", "{done} and {done}", "{0} and {0}", "done");
        Check($"{(int)done}x and {(int)done}", "{done}x and {done}", "{0}x and {0}", "done");
        Check($"{done:N0} and {done:N0}", "{done} and {done}", "{0:N0} and {0:N0}", "done");
        Check($"{done} and {@done}", "{done} and {done}", "{0} and {0}", "done");
    }

    [Test]
    public void MsgId_When_ACastAndThePlainValueAreWritten_Then_TheyAreTwoArguments()
    {
        var done = 1;
        var ratio = 2.7;

        var shape = Check($"{(int)done}x and {done}", "{done}x and {1}", "{0}x and {1}", "done", "1");
        Check($"{ratio} vs {(int)ratio}", "{ratio} vs {1}", "{0} vs {1}", "ratio", "1");
        Check($"{(int)ratio} vs {(long)ratio}", "{ratio} vs {1}", "{0} vs {1}", "ratio", "1");
        Check($"{(long)(int)ratio} vs {(int)ratio}", "{ratio} vs {1}", "{0} vs {1}", "ratio", "1");
        Check($"{(int)ratio} vs {ratio} vs {this.ratio} vs {(int)this.ratio}", "{ratio} vs {1} vs {1} vs {ratio}", "{0} vs {1} vs {1} vs {0}", "ratio", "1");

        shape.Fallbacks.Should().ContainSingle().Which.Reason.Should().Be(MsgIdFallbackReason.NameWithAnotherCast);
    }

    [Test]
    public void MsgId_When_TheSameCastOfANameIsWrittenTwice_Then_ItIsOneArgument()
    {
        var ratio = 2.7;

#pragma warning disable SA1003, SA1008, SA1009, SA1119 // The spacing and parentheses the rule normalizes are what the test is about.
        var shape = Check($"{(int)ratio} and {( int ) ratio}", "{ratio} and {ratio}", "{0} and {0}", "ratio");
        Check($"{(int)ratio} and {(int)(ratio)} and {((int)this.ratio)}", "{ratio} and {ratio} and {ratio}", "{0} and {0} and {0}", "ratio");
#pragma warning restore SA1003, SA1008, SA1009, SA1119
        Check($"{(long)(int)ratio} and {(long)(int)ratio}", "{ratio} and {ratio}", "{0} and {0}", "ratio");

        // A cast repeated at once changes nothing, so it is the same cast.
        Check($"{(int)(int)ratio} and {(int)ratio}", "{ratio} and {ratio}", "{0} and {0}", "ratio");

        shape.Fallbacks.Should().BeEmpty();
    }

    [Test]
    public void MsgId_When_AnUnnamedExpressionIsWrittenTwice_Then_EachHoleIsAnArgument()
    {
        var i = 0;

        Check($"{GetCount()} and {GetCount()}", "{0} and {1}", "{0} and {1}", "0", "1");
        Check($"{i++} then {i++}", "{0} then {1}", "{0} then {1}", "0", "1");
    }

    [Test]
    public void MsgId_When_AnIdentifierHasCombiningMarks_Then_ItIsANamePath()
    {
        // Built as the compiler builds $"{गिनती} फ़ाइलें" (StyleCop allows only Latin identifiers here); the vowel signs are combining marks.
        var format = new LocalizeFormat(10, 1);
        format.AppendFormatted(3, expression: "गिनती");
        format.AppendLiteral(" फ़ाइलें");

        Check(format, "{गिनती} फ़ाइलें", "{0} फ़ाइलें", "गिनती");
    }

    [Test]
    public void MsgId_When_NamePathsWrittenDifferentlyHaveTheSameName_Then_TheyAreOneArgument()
    {
        var maybe = new List<int>();
        string? name = "Kim";
        var @event = "e";

        // The same name is one argument: this., base., !, ?. against ., parentheses, @ and whitespace do not make another argument.
#pragma warning disable SA1101, SA1019, SA1119 // The field written without this., with parentheses and with spaces is what the test is about.
        var shape = Check($"{this.total} and {total}", "{total} and {total}", "{0} and {0}", "total");
        Check($"{total}/{this.total}/{(total)}/{this . total}", "{total}/{total}/{total}/{total}", "{0}/{0}/{0}/{0}", "total");
#pragma warning restore SA1101, SA1019, SA1119
        Check($"{maybe.Count} {maybe?.Count} {maybe!.Count}", "{maybe.Count} {maybe.Count} {maybe.Count}", "{0} {0} {0}", "maybe.Count");
        Check($"{name!} and {name}", "{name} and {name}", "{0} and {0}", "name");
        Check($"{@event} and {@event!}", "{event} and {event}", "{0} and {0}", "event");

        shape.Fallbacks.Should().BeEmpty();
        shape.Expressions.Should().Equal("this.total");
        shape.Sources.Should().Equal(0);
        shape.HoleArguments.Should().Equal(0, 0);
    }

    [Test]
    public void MsgId_When_NamePathsWithTheSameNameHaveAnotherFormat_Then_TheLaterIsNamedByItsIndex()
    {
#pragma warning disable SA1101 // The field written without this. is what the test is about.
        var shape = Check($"{this.total:N0} and {total}", "{total} and {1}", "{0:N0} and {1}", "total", "1");
        Check($"{this.total:N0} and {total} and {this.total}", "{total} and {1} and {1}", "{0:N0} and {1} and {1}", "total", "1");
#pragma warning restore SA1101

        shape.Fallbacks.Should().ContainSingle().Which.Reason.Should().Be(MsgIdFallbackReason.NameWithAnotherFormat);
    }

    [Test]
    public void MsgId_When_TheSameNameHasAnotherFormatOrAlignment_Then_TheLaterIsNamedByItsIndex()
    {
        var size = 1.25;

        var shape = Check($"{size:N1} and {size:N2}", "{size} and {1}", "{0:N1} and {1:N2}", "size", "1");
        Check($"{size,5} and {size}", "{size} and {1}", "{0,5} and {1}", "size", "1");
        Check($"{size:N1} {size:N2} {size:N2} {size:N1}", "{size} {1} {1} {size}", "{0:N1} {1:N2} {1:N2} {0:N1}", "size", "1");

        shape.Fallbacks.Should().ContainSingle().Which.Reason.Should().Be(MsgIdFallbackReason.NameWithAnotherFormat);
    }

    [Test]
    public void MsgId_When_TheTextHasBraces_Then_TheyAreDoubled()
    {
        var done = 1;

        Check($"{{x}} {done} }}", "{{x}} {done} }}", "{{x}} {0} }}", "done");
        Check($$"""{{{done}}} raw""", "{{{done}}} raw", "{{{0}}} raw", "done");
        Check($$"""{ {{done}} } raw""", "{{ {done} }} raw", "{{ {0} }} raw", "done");
        Check($@"a\b {done}", "a\\b {done}", "a\\b {0}", "done");
    }

    [Test]
    public void MsgId_When_APlural_Then_ThePluralTextsNamesComeFirstAndTheSingularSharesThem()
    {
        var n = 3;
        var name = "Kim";
        var dir = "C:";

        var plural = CheckPlural($"{name} has one file", $"{n} files of {name}", "{name} has one file", "{n} files of {name}", "n", "name");
        CheckPlural($"One file in {dir}", $"{n} files", "One file in {dir}", "{n} files", "n", "dir");
        CheckPlural($"{GetDirectory()} has one file", $"{n} files in {GetDirectory()}", "{1} has one file", "{n} files in {1}", "n", "1");
        CheckPlural($"{GetDirectory()} has one", $"{n} files", "{1} has one", "{n} files", "n", "1");
#pragma warning disable SA1101 // The field written without this. is what the test is about.
        var shared = CheckPlural($"{this.total} file", $"{total} files", "{total} file", "{total} files", "total");
#pragma warning restore SA1101

        shared.SingularHoleArguments.Should().Equal(0);
        shared.FindCountArguments("this.total").Should().Be(1UL);
        shared.FindCountArguments("total!").Should().Be(1UL);

        plural.Sources.Should().Equal(0, 1);
        plural.SingularHoleArguments.Should().Equal(1);
    }

    [Test]
    public void FindCountArguments_When_TheSameCountTextIsPassedAgain_Then_ItsNameIsNotDerivedAgain()
    {
        // A plural created again passes the same constant count text, which is not its name here, so deriving it again would allocate.
        const string count = "this.total";
        var shape = MsgIdShape.Create(new[] { MsgIdPart.Hole(count, 0, null), MsgIdPart.Literal(" files") });
        shape.FindCountArguments(count).Should().Be(1UL);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var again = shape.FindCountArguments(count);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        again.Should().Be(1UL);
        allocated.Should().Be(0);
        shape.FindCountArguments("other!").Should().Be(0UL);
        shape.FindCountArguments(new string(count.ToCharArray())).Should().Be(1UL, "another string with the same text has the same name");
        shape.FindCountArguments("total!").Should().Be(1UL);
    }

    [Test]
    public void MsgId_When_ThePluralsTextsRepeatAnUnnamedExpression_Then_EachSingularHoleSharesOnePluralHole()
    {
        var n = 3;

        var plural = CheckPlural($"{GetDirectory()} and {GetDirectory()} one", $"{n} in {GetDirectory()} and {GetDirectory()}", "{1} and {2} one", "{n} in {1} and {2}", "n", "1", "2");
        CheckPlural($"{(int)n} file", $"{n} files", "{1} file", "{n} files", "n", "1");

        plural.SingularHoleArguments.Should().Equal(1, 2);
    }

    [Test]
    public void MsgId_When_APluralHasAConstantSingular_Then_ItIsTheMsgIdAsWritten()
    {
        var count = 3;
        LocalizeFormat pluralText = $"{count:N0} files";
        var singular = LocalizeFormat.FromString("One file");
        var legacy = LocalizeFormat.FromString("{0} file");

        var shape = MessageShapeCache.GetPlural(in pluralText, in singular).Shape;
        var legacyShape = MessageShapeCache.GetPlural(in pluralText, in legacy).Shape;

        shape.MsgId.Should().Be("One file");
        shape.PluralMsgId.Should().Be("{count} files");
        shape.IndexedFormat.Should().Be("One file");
        shape.PluralIndexedFormat.Should().Be("{0:N0} files");
        legacyShape.IndexedFormat.Should().Be("{0:N0} file");
    }

    [Test]
    public void IndexedFormat_When_AConstantSingularWritesAFormat_Then_ANameTakesTheCodesAndANumberKeepsIt()
    {
        var count = 3;
        LocalizeFormat namedPlural = $"{count:N0} files";
        LocalizeFormat numberedPlural = $"{count + 1:N0} files";
        var namedSingular = LocalizeFormat.FromString("{count:N1} file");
        var numberedSingular = LocalizeFormat.FromString("{0:N1} file");

        MessageShapeCache.GetPlural(in namedPlural, in namedSingular).Shape.IndexedFormat.Should().Be("{0:N0} file");
        MessageShapeCache.GetPlural(in numberedPlural, in numberedSingular).Shape.IndexedFormat.Should().Be("{0:N1} file");
    }

    private static MsgIdShape Check(LocalizeFormat format, string msgId, string indexedFormat, params string[] names)
    {
        var shape = format.GetShape()!.Shape;
        var readBack = new List<string>();

        shape.MsgId.Should().Be(msgId);
        shape.IndexedFormat.Should().Be(indexedFormat);
        shape.Names.Should().Equal(names);
        format.Id.Should().Be(msgId);
        NamedHoles.GetArgumentNames(msgId, null, readBack).Should().Be(names.All(x => char.IsDigit(x[0])) ? NamedLayout.Numbered : NamedLayout.Named);
        readBack.Should().Equal(names, "the scanner reads the arguments of the msgid in the order the rule gave them");
        NamedHoles.TryConvert(msgId, shape.Names, shape.Suffixes, shape.IsNumbered).Should().Be(indexedFormat);
        return shape;
    }

    private static MsgIdShape CheckPlural(LocalizeFormat text, LocalizeFormat pluralText, string msgId, string pluralMsgId, params string[] names)
    {
        var shape = MessageShapeCache.GetPlural(in pluralText, in text).Shape;
        var readBack = new List<string>();

        shape.MsgId.Should().Be(msgId);
        shape.PluralMsgId.Should().Be(pluralMsgId);
        shape.Names.Should().Equal(names);
        NamedHoles.GetArgumentNames(msgId, pluralMsgId, readBack).Should().Be(NamedLayout.Named);
        readBack.Should().Equal(names, "the scanner reads msgid_plural's names first, then those only in msgid");
        return shape;
    }

    private static int GetCount() => 4;

    private static string GetDirectory() => "D:";
}
