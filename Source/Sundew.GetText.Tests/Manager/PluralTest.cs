// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Plural forms come from the catalog's Plural-Forms header, evaluated unsigned (decision 21), and the count can change (plan: plural).
/// </summary>
[NotInParallel("CatalogRefresh")]
public class PluralTest
{
    [Test]
    [Arguments(1L, "{0} файл")]
    [Arguments(2L, "{0} файла")]
    [Arguments(5L, "{0} файлов")]
    [Arguments(11L, "{0} файлов")]
    [Arguments(21L, "{0} файл")]
    [Arguments(22L, "{0} файла")]
    [Arguments(101L, "{0} файл")]
    [Arguments(-22L, "{0} файла")] // Decision 21: evaluated as the unsigned value 2^64 - 22, which ends in 94, so form 1.
    public void LN_When_Russian_Then_TheHeaderFormulaChoosesTheForm(long count, string expectedForm)
    {
        LocalizationManager.Current.Culture = Cultures.Russian;

        var files = LN($"{count} file", $"{count} files", count);

        files.Value.Should().Be(string.Format(Cultures.Russian, expectedForm, count));
    }

    [Test]
    public void LNC_When_Russian_Then_TheContextPluralUsesTheSameFormula()
    {
        LocalizationManager.Current.Culture = Cultures.Russian;
        var count = 22;

        LNC("Disk", $"{count} file", $"{count} files", count).Value.Should().Be("22 файла на диске");
    }

    [Test]
    public void Count_When_Set_Then_TheFormIsChosenAgainAndTheCountArgumentIsReplaced()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var files = LN("{0} file", "{0} files", 1);
        var changes = new List<string?>();
        files.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        files.Value.Should().Be("1 fil");
        files.Arguments.Should().Equal(1L);

        files.Count = 5;

        files.Value.Should().Be("5 filer");
        files.Arguments.Should().Equal(5L);
        changes.Should().Equal(nameof(LocalizedPlural.Count), nameof(LocalizedPlural.Value));
    }

    [Test]
    public void Count_When_SetWithExplicitArguments_Then_TheHoleWrittenLikeTheCountIsReplaced()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var name = "Kim";
        var count = 1;
        var files = LN($"{name} has one file", $"{name} has {count} files", count);
        files.Value.Should().Be("Kim har én fil");

        files.Count = 3;

        files.Value.Should().Be("Kim har 3 filer");
        files.Arguments.Should().Equal("Kim", 3);
    }

    [Test]
    public void Count_When_TwoHolesHaveTheSameValue_Then_OnlyTheHoleWrittenLikeTheCountIsReplaced()
    {
        // Review wf8 and decision 3: with done == total the count's hole could not be told apart by value; it is found by how it is written.
        LocalizationManager.Current.Culture = Cultures.Danish;
        var done = 5;
        var total = 5;
        var files = LN($"{done} of {total} file", $"{done} of {total} files", total);

        files.Count = 1;

        files.Count.Should().Be(1);
        files.Arguments.Should().Equal(5, 1);
        files.Value.Should().Be("5 of 1 file");
    }

    [Test]
    public void Count_When_TheCountIsTheSecondHole_Then_ItIsTheOneReplaced()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var done = 2;
        var total = 5;
        var files = LN($"{done} of {total} file", $"{done} of {total} files", total);

        files.Count = 7;

        files.Arguments.Should().Equal(2, 7);
        files.Value.Should().Be("2 of 7 files");
    }

    [Test]
    public void Count_When_SetToTheSameValue_Then_NothingIsRaised()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var files = LN("{0} file", "{0} files", 2);
        var notifications = 0;
        files.PropertyChanged += (_, _) => notifications++;

        files.Count = 2;

        notifications.Should().Be(0);
    }

    [Test]
    [Arguments(1L, "Én fil")]
    [Arguments(4L, "4 filer")]
    public void LN_When_TheSingularIsPlainAndThePluralInterpolated_Then_TheMixedOverloadIsUsed(long count, string expected)
    {
        LocalizationManager.Current.Culture = Cultures.Danish;

        LN("One file", $"{count} files", count).Value.Should().Be(expected);
    }

    [Test]
    [Arguments(1L, "Kim har én fil")]
    [Arguments(2L, "Kim har 2 filer")]
    public void LN_When_BothFormsHaveTheSameHoles_Then_OneArgumentListServesBothForms(long count, string expected)
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var name = "Kim";

        LN($"{name} has one file", $"{name} has {count} files", count).Value.Should().Be(expected);
    }

    [Test]
    [Arguments(0L, "0 fichier")]
    [Arguments(1L, "1 fichier")]
    [Arguments(2L, "2 fichiers")]
    public void LN_When_French_Then_ZeroIsSingular(long count, string expected)
    {
        LocalizationManager.Current.Culture = Cultures.French;

        LN($"{count} file", $"{count} files", count).Value.Should().Be(expected);
    }

    [Test]
    public void LN_When_TheCultureChanges_Then_TheFormulaOfTheNewCatalogIsUsed()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var count = 0;
        var files = LN($"{count} file", $"{count} files", count);
        files.Value.Should().Be("0 filer");

        LocalizationManager.Current.Culture = Cultures.French;

        files.Value.Should().Be("0 fichier");
    }

    [Test]
    public void Count_When_TheSameExpressionIsInTwoHoles_Then_BothAreReplaced()
    {
        // The two holes written alike are one argument of the named msgid "{total} files: {done} of {total}".
        LocalizationManager.Current.Culture = Cultures.Danish;
        var done = 2;
        var total = 5;
        var files = LN($"{total} file: {done} of {total}", $"{total} files: {done} of {total}", total);

        files.Count = 9;

        files.PluralText.Should().Be("{total} files: {done} of {total}");
        files.Arguments.Should().Equal(9, 2);
        files.Value.Should().Be("9 files: 2 of 9");
    }

    [Test]
    public void Count_When_TheHoleIsACastOfTheCount_Then_ItIsReplacedInTheHolesType()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var total = 5L;
        var files = manager.Plural(Texts.Domain, $"{(int)total} file", $"{(int)total} files", total);

        files.Count = 7;

        files.Arguments.Should().Equal(7);
        files.Arguments[0].Should().BeOfType<int>();
        files.Value.Should().Be("7 filer");
    }

    [Test]
    public void Count_When_ACountThatDidNotFitTheHolesTypeIsFollowedByOneThatFits_Then_TheHoleGetsItsTypeBack()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var total = 5L;
        var files = manager.Plural(Texts.Domain, $"{(int)total} file", $"{(int)total} files", total);

        files.Count = long.MaxValue;
        files.Arguments[0].Should().BeOfType<long>();
        files.Count = 3;

        files.Arguments[0].Should().BeOfType<int>();
        files.Arguments.Should().Equal(3);
    }

    [Test]
    public void Count_When_TheHoleIsAVerbatimIdentifier_Then_ItIsReplaced()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var total = 5;
        var files = manager.Plural(Texts.Domain, $"{@total} file", $"{@total} files", total);

        files.Count = 7;

        files.Arguments.Should().Equal(7);
        files.Value.Should().Be("7 filer");
    }

    [Test]
    public void Count_When_TheCountIsAMemberAccess_Then_TheHoleWithTheSameMemberIsReplaced()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var items = new List<int> { 1, 2 };
        var done = 1;
        var files = LN($"{done} of {items.Count} item", $"{done} of {items.Count} items", items.Count);

        files.Count = 9;

        files.Arguments.Should().Equal(1, 9);
        files.Value.Should().Be("1 of 9 items");
    }

    [Test]
    public void Count_When_NoHoleIsWrittenLikeTheCount_Then_OnlyTheFormChanges()
    {
        // Through the manager, the dynamic API the analyzer does not check, since SGT0004 reports this call on LN.
        var manager = new LocalizationManager(Cultures.Danish);
        var total = 5;
        var shown = total;
        using var trace = new TraceRecorder("No hole of this plural is written like its count");
        var files = manager.Plural(Texts.Domain, $"No hole of this plural is written like its count: {shown} file", $"No hole of this plural is written like its count: {shown} files", total);

        files.Count = 1;
        files.Count = 2;

        files.Arguments.Should().Equal(5);
        files.Value.Should().Be("No hole of this plural is written like its count: 5 files");
        trace.Messages.Should().ContainSingle().Which.Should().Contain("'total'").And.Contain("SGT0004");
    }

    [Test]
    public void Plural_When_CalledOnTheManager_Then_TheCompilerFillsTheCountExpression()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var done = 2;
        var total = 5;
        var files = manager.Plural(Texts.Domain, $"{done} of {total} file", $"{done} of {total} files", total);
        var particular = manager.ParticularPlural(Texts.Domain, "Disk", "One file", $"{done} of {total} files", total);

        files.Count = 7;
        particular.Count = 7;

        files.Arguments.Should().Equal(2, 7);
        particular.Arguments.Should().Equal(2, 7);
    }

    [Test]
    public void LN_When_CalledThroughFor_Then_DomainTextsPassesTheCountExpression()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var done = 2;
        var total = 5;
        var files = For(manager).LN($"{done} of {total} file", $"{done} of {total} files", total);
        var mixed = For(manager).LN("One file", $"{done} of {total} files", total);
        var particular = For(manager).LNC("Disk", $"{done} of {total} file", $"{done} of {total} files", total);
        var mixedParticular = For(manager).LNC("Disk", "One file", $"{done} of {total} files", total);

        foreach (var plural in new[] { files, mixed, particular, mixedParticular })
        {
            plural.Count = 7;
            plural.Arguments.Should().Equal(2, 7);
        }
    }

    [Test]
    public void Plural_When_AWrapperPassesOnItsCountText_Then_ItIsUsed()
    {
        // A count text written in the call is error SGT0011; a method of your own passes on its own [CallerArgumentExpression] parameter.
        var manager = new LocalizationManager(Cultures.Danish);
        var done = 2;
        var total = 5;
        var files = Files(manager, $"{done} of {total} file", $"{done} of {total} files", done);

        files.Count = 7;

        files.Arguments.Should().Equal(7, 5);
    }

    [Test]
    public void Plural_When_TheCountExpressionIsNull_Then_NoHoleIsReplacedAndNothingIsTraced()
    {
        var manager = new LocalizationManager(Cultures.Danish);
        var total = 5;
        using var trace = new TraceRecorder("A plural without a count link");
#pragma warning disable SGT0011 // The runtime gets null when the compiler fills in no text (a caller without C# 10, reflection); that is what this test is about.
        var files = manager.Plural(Texts.Domain, $"A plural without a count link: {total} file", $"A plural without a count link: {total} files", total, null);
#pragma warning restore SGT0011

        files.Count = 7;

        files.Arguments.Should().Equal(5);
        files.Value.Should().Be("A plural without a count link: 5 files");
        trace.Messages.Should().BeEmpty();
    }

    private static LocalizedPlural Files(LocalizationManager manager, LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression("count")] string? countExpression = null)
    {
        return manager.Plural(Texts.Domain, text, pluralText, count, countExpression);
    }
}
