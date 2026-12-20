// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizedFormatTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System;
using System.Collections.Generic;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Formatted live values and the run-time argument API (plan: Bound values, design 5.7 and 5.8, review 3b).
/// </summary>
[NotInParallel("CatalogRefresh")]
public class LocalizedFormatTest
{
    [Test]
    public void Indexer_When_Set_Then_TheValueIsReformattedAndRaised()
    {
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.Danish;
        var name = "Kim";
        var signedIn = manager.Format(Texts.Domain, $"Signed in as {name}");
        var changes = new List<string?>();
        signedIn.PropertyChanged += (_, e) => changes.Add(e.PropertyName + "=" + signedIn.Value);
        signedIn.Value.Should().Be("Logget ind som Kim");
        signedIn.ArgumentCount.Should().Be(1);

        signedIn[0] = "Bo";

        signedIn.Value.Should().Be("Logget ind som Bo");
        signedIn[0].Should().Be("Bo");
        changes.Should().Equal("Value=Logget ind som Bo");
    }

    [Test]
    public void ParticularFormat_When_Created_Then_TheContextAndFormatAreKept()
    {
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.Danish;
        var count = 2;

        var format = manager.ParticularFormat(Texts.Domain, "Toolbar", $"{count} file");

        format.Context.Should().Be("Toolbar");
        format.Text.Should().Be("{count} file");
        format.Value.Should().Be("2 file");
        format[0] = 5;
        format.Value.Should().Be("5 file");
    }

    [Test]
    public void Value_When_TheLanguageChangesButThePatternIsNotTranslated_Then_TheNumbersAreReformatted()
    {
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.Danish;
        var amount = 1234.5;
        var total = L($"Total: {amount:N2}");
        var format = manager.Format(Texts.Domain, $"Total: {amount:N2}");
        var notifications = new List<string>();
        total.PropertyChanged += (_, _) => notifications.Add(total.Value);
        total.Value.Should().Be("Total: 1.234,50");

        manager.Culture = Cultures.UsEnglish;

        notifications.Should().Equal("Total: 1,234.50");
        format.Value.Should().Be("Total: 1,234.50");
    }

    [Test]
    public void Format_When_ThePatternIsKnownOnlyAtRunTime_Then_TheArgumentsAreSetLater()
    {
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.Danish;

        var signedIn = manager.Format(Texts.Domain, null, "Signed in as {0}", 1);

        signedIn.Value.Should().Be("Logget ind som ");
        signedIn[0] = "Kim";
        signedIn.Value.Should().Be("Logget ind som Kim");
        manager.Culture = Cultures.French;
        signedIn.Value.Should().Be("Connecté en tant que Kim");
    }

    [Test]
    public void Format_When_TheFormatIsAStringVariable_Then_ItHasAnArgumentForEachPlaceholder()
    {
        // Review wf8: a string converted implicitly to LocalizeFormat, which gave a format with no arguments, and setting one threw
        // IndexOutOfRangeException.
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.Danish;
        string pattern = "Signed in as {0}";
        string toolbar = "{0} file";

        var signedIn = manager.Format(Texts.Domain, pattern);
        var files = manager.ParticularFormat(Texts.Domain, "Toolbar", toolbar);

        signedIn.ArgumentCount.Should().Be(1);
        signedIn.Value.Should().Be("Logget ind som ");
        signedIn[0] = "Carol";
        signedIn.Value.Should().Be("Logget ind som Carol");
        files.Context.Should().Be("Toolbar");
        files.ArgumentCount.Should().Be(1);
        files[0] = 5;
        files.Value.Should().Be("5 file");
    }

    [Test]
    [Arguments("Open", 0)]
    [Arguments("Use {x}", 0)]
    [Arguments("{{literal}}", 0)]
    [Arguments("{1} of {0}", 2)]
    [Arguments("{0}, {0:N2} and {2,-5}", 3)]
    public void Format_When_TheFormatIsAString_Then_TheArgumentsGoUpToTheHighestPlaceholder(string format, int expectedCount)
    {
        LocalizationManager.Current.Format(Texts.Domain, format).ArgumentCount.Should().Be(expectedCount);
    }

    [Test]
    public void Indexer_When_TheIndexIsNotAnArgument_Then_ArgumentOutOfRangeException()
    {
        var format = LocalizationManager.Current.Format(Texts.Domain, "Open");

        var set = () => format[0] = "Carol";
        var get = () => format[-1];

        set.Should().Throw<ArgumentOutOfRangeException>().WithMessage("*has 0 argument(s)*");
        get.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Test]
    public void Format_When_TheArgumentIsARegisteredEnum_Then_ItIsTranslated()
    {
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.Danish;
        var status = manager.Format(Texts.Domain, null, "Status: {0}", 1);

        status[0] = Status.InProgress;

        status.Value.Should().Be("Tilstand: I gang");
        manager.Culture = Cultures.French;
        status.Value.Should().Be("Statut : En cours");
    }

    [Test]
    public void GetFormattedString_When_GivenRunTimeArguments_Then_TheTranslationIsFormattedWithEnumsTranslated()
    {
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.Danish;

        manager.GetFormattedString(Texts.Domain, null, "Status: {0}", new object?[] { Status.InProgress }).Should().Be("Tilstand: I gang");
        manager.GetFormattedString(Texts.Domain, null, "Balance: {0:N2}", new object?[] { 1234.5 }).Should().Be("Saldo: 1.234,50");
        manager.GetFormattedString(Texts.Domain, "Menu", "Open", Array.Empty<object?>()).Should().Be("Åbn (menu)");
        manager.GetFormattedString(Texts.Domain, null, "Hello {0}", new object?[] { DayOfWeek.Monday }).Should().Be("Hej Monday");
    }

    [Test]
    public void GetFormattedString_When_TheTranslationIsBroken_Then_TheMsgidIsFormattedInstead()
    {
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.Danish;

        manager.GetFormattedString(Texts.Domain, null, "Broken {0}", new object?[] { "x" }).Should().Be("Broken x");
    }

    [Test]
    public void GetFormattedPluralString_When_GivenRunTimeArguments_Then_TheFormIsChosenAndFormatted()
    {
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.Danish;

        manager.GetFormattedPluralString(Texts.Domain, null, "{0} has one file", "{0} has {1} files", 2, new object?[] { "Kim", 2 }).Should().Be("Kim har 2 filer");
        manager.GetFormattedPluralString(Texts.Domain, null, "{0} file", "{0} files", 3, Array.Empty<object?>()).Should().Be("3 filer");
        manager.GetFormattedPluralString(Texts.Domain, "Disk", "{0} file", "{0} files", 1, Array.Empty<object?>()).Should().Be("1 fil på disken");
        manager.GetFormattedPluralString(Texts.Domain, null, "{0} has one file", "{0} has {1} files", 1, new object?[] { Status.Idle, 1 }).Should().Be("Ledig har én fil");
    }

    [Test]
    public void GetFormattedPluralString_When_TheArgumentsDoNotFitTheTranslation_Then_TheMsgidIsFormattedAndNothingThrows()
    {
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.Danish;

        var act = () => manager.GetFormattedPluralString(Texts.Domain, null, "{0} has one file", "{0} has {1} files", 2, new object?[] { "Kim" });

        act.Should().NotThrow().Which.Should().Be("{0} har {1} filer");
    }
}
