// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConversionTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Live translations convert to their current value (decision 2: a live object with an implicit conversion to string).
/// </summary>
public class ConversionTest
{
    [Test]
    public void ImplicitConversion_When_AssignedToAString_Then_TheCurrentValueIsUsed()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var count = 2;

        string open = L("Open");
        string files = LN($"{count} file", $"{count} files", count);
        string format = LocalizationManager.Current.Format(Texts.Domain, $"Hello {count}");
        string status = LocalizationManager.Current.EnumText(Status.InProgress);

        open.Should().Be("Åbn");
        files.Should().Be("2 filer");
        format.Should().Be("Hej 2");
        status.Should().Be("I gang");
    }

    [Test]
    public void ToString_When_Called_Then_TheCurrentValueIsReturned()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var open = L("Open");
        open.ToString().Should().Be("Åbn");

        LocalizationManager.Current.Culture = Cultures.French;

        open.ToString().Should().Be("Ouvrir");
        $"{open}".Should().Be("Ouvrir");
    }

    [Test]
    public void ImplicitConversion_When_TheTextIsNull_Then_TheStringIsNull()
    {
        LocalizedText? text = null;
        LocalizedPlural? plural = null;
        LocalizedFormat? format = null;
        LocalizedEnum<Status>? status = null;

        string? fromText = text;
        string? fromPlural = plural;
        string? fromFormat = format;
        string? fromStatus = status;

        fromText.Should().BeNull();
        fromPlural.Should().BeNull();
        fromFormat.Should().BeNull();
        fromStatus.Should().BeNull();
    }
}
