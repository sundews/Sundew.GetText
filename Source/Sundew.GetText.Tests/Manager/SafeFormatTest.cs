// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SafeFormatTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// A broken translation never makes a live value throw (design 5.8).
/// </summary>
public class SafeFormatTest
{
    [Test]
    public void Value_When_TheTranslationHasABrokenPlaceholder_Then_TheMsgidIsFormattedInstead()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var name = "x";

        var text = L($"Broken {name}");

        text.Value.Should().Be("Broken x");
        LocalizationManager.Current.GetString(Texts.Domain, $"Broken {name}").Should().Be("Broken x");
    }

    [Test]
    public void Value_When_TheTranslationAndTheMsgidAreBroken_Then_TheTranslationIsReturnedUnformattedWithoutThrowing()
    {
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.Danish;
        var bad = manager.Format(Texts.Domain, null, "Bad {1}", 1);
        bad[0] = "x";

        var act = () => bad.Value;

        act.Should().NotThrow().Which.Should().Be("Dårlig {1}");
    }

    [Test]
    public void Value_When_TheTextIsNotFormatted_Then_BracesAreShownAsTheyAre()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;

        L("Use {x}").Value.Should().Be("Use {x}");
    }
}
