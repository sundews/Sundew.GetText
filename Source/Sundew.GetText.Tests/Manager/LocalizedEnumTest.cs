// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizedEnumTest.cs" company="Sundews">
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
/// Enum texts registered by the generator.
/// </summary>
[NotInParallel("CatalogRefresh")]
public class LocalizedEnumTest
{
    [Test]
    public void Member_When_Set_Then_TheValueIsTranslatedAndRaised()
    {
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.Danish;
        var status = manager.EnumText(Status.Idle);
        var changes = new List<string?>();
        status.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        status.Text.Should().Be("Ledig");

        status.Member = Status.InProgress;

        status.Text.Should().Be("I gang");
        changes.Should().Equal(nameof(LocalizedEnum<Status>.Member), nameof(LocalizedEnum<Status>.Text));
        manager.Culture = Cultures.French;
        status.Text.Should().Be("En cours");
    }

    [Test]
    public void L_When_AnArgumentIsARegisteredEnum_Then_ItIsTranslated()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var status = Status.InProgress;

        var text = L($"Status: {status}");

        text.Text.Should().Be("Tilstand: I gang");
        LocalizationManager.Current.Culture = Cultures.French;
        text.Text.Should().Be("Statut : En cours");
    }

    [Test]
    public void L_When_AnArgumentIsAnUnregisteredEnum_Then_TheMemberNameIsUsed()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var day = DayOfWeek.Monday;

        L($"Hello {day}").Text.Should().Be("Hej Monday");
        LocalizationManager.Current.GetEnumString(day).Should().Be("Monday");
        LocalizationManager.Current.EnumText(day).Text.Should().Be("Monday");
    }

    [Test]
    public void GetEnumString_When_AContextIsGiven_Then_ItOverridesTheTypeName()
    {
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.Danish;

        manager.GetEnumString(Status.InProgress).Should().Be("I gang");
        manager.GetEnumString(Status.InProgress, "StatusShort").Should().Be("Igang");
        manager.EnumText(Status.InProgress, "StatusShort").Text.Should().Be("Igang");
        manager.EnumText(Status.InProgress, "StatusShort").Context.Should().Be("StatusShort");
    }

    [Test]
    public void GetEnumString_When_TheValueIsBoxed_Then_TheRegisteredTextIsUsed()
    {
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.Danish;
        Enum boxed = Status.InProgress;

        manager.GetEnumString(boxed).Should().Be("I gang");
        EnumTexts.TryGet(boxed, out var text).Should().BeTrue();
        text.Should().Be(new LocalizableText(Texts.Domain, "Status", "In progress"));
        EnumTexts.TryGet(DayOfWeek.Friday, out _).Should().BeFalse();
    }

    [Test]
    public void GetEnumString_When_TheMemberHasNoLocalizedAttribute_Then_TheMemberNameIsTheMsgid()
    {
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.French;

        manager.GetEnumString(Status.Idle).Should().Be("Inactif");
        EnumTexts.TryGet(Status.Idle, out var text).Should().BeTrue();
        text.Id.Should().Be("Idle");
    }
}
