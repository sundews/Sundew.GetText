// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConverterTranslationTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Tests;

using System;
using System.Collections.Generic;
using System.Globalization;
using AwesomeAssertions;
using Sundew.GetText.Internal;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The Converter of {sgt:Localize}: it maps the Value to the text to translate, and the request translates the result as it translates a
/// Value without a converter, on WinUI, WPF and Avalonia alike.
/// </summary>
public class ConverterTranslationTest
{
    private const string OwnDomain = "ConverterOwn";
    private const string ExtensionDomain = "ConverterExtension";

    [Test]
    public void Translate_When_TheConverterReturnsALocalizableText_Then_ItIsTranslatedInItsOwnDomainAndContext()
    {
        var request = Request("Ignored", string.Empty, new FakeConversion(_ => new LocalizableText(OwnDomain, "Status", "Working…")));

        request.Translate(Danish(), WithValue(1), null).Should().Be("Arbejder…");
    }

    [Test]
    public void Translate_When_TheConverterReturnsAString_Then_ItIsLookedUpInTheExtensionsDomainAndContext()
    {
        var request = Request("Menu", string.Empty, new FakeConversion(_ => "Open"));

        request.Translate(Danish(), WithValue(1), null).Should().Be("Åbn (menu)");
    }

    [Test]
    public void Translate_When_TheConverterReturnsAnEnum_Then_ItsEnumTextIsShown()
    {
        var request = Request(null, string.Empty, new FakeConversion(_ => DayOfWeek.Monday));

        request.Translate(Danish(), WithValue(1), null).Should().Be("Monday");
    }

    [Test]
    public void Translate_When_TheConverterReturnsALiveText_Then_ItsValueIsShown()
    {
        var manager = Danish();
        var request = Request(null, string.Empty, new FakeConversion(_ => manager.Text(OwnDomain, "Open")));

        request.Translate(manager, WithValue(1), null).Should().Be("Åbn");
    }

    [Test]
    public void Translate_When_TheConverterReturnsNothing_Then_NothingIsShown()
    {
        Request(null, string.Empty, new FakeConversion(_ => null)).Translate(Danish(), WithValue(1), null).Should().BeEmpty();
        Request(null, string.Empty, new FakeConversion(_ => default(LocalizableText))).Translate(Danish(), WithValue(1), null).Should().BeEmpty();
        Request(null, "Status: {0}", new FakeConversion(_ => default(LocalizableText))).Translate(Danish(), WithValue(1), null).Should().Be("Status: ");
    }

    [Test]
    public void Translate_When_TheConverterIsCalled_Then_ItGetsTheValueTheManagersCultureAndTheParameter()
    {
        var manager = Danish();
        var conversion = new FakeConversion(_ => "Open", "Short");
        var request = Request(null, string.Empty, conversion);

        request.Translate(manager, WithValue(7), null);
        manager.Culture = CultureInfo.GetCultureInfo("de");
        request.Translate(manager, WithValue(7), null);

        conversion.Calls.Should().Equal((7, "da", "Short"), (7, "de", "Short"));
    }

    [Test]
    public void Translate_When_TheValueIsNotSet_Then_TheConverterIsNotCalled()
    {
        var conversion = new FakeConversion(_ => "Open");

        Request(null, string.Empty, conversion).Translate(Danish(), ArgumentInput.Empty, null).Should().BeEmpty();
        Request(null, "Status: {0}", conversion).Translate(Danish(), ArgumentInput.Empty, null).Should().Be("Status: ");
        conversion.Calls.Should().BeEmpty();
    }

    [Test]
    public void Translate_When_TheValueIsNull_Then_TheConverterIsCalledWithNull()
    {
        var conversion = new FakeConversion(value => value is null ? "Open" : "Save");

        Request(null, string.Empty, conversion).Translate(Danish(), WithValue(null), null).Should().Be("Åbn");
        conversion.Calls.Should().ContainSingle().Which.Value.Should().BeNull();
    }

    [Test]
    public void Translate_When_TheTextTakesTheValueAsZero_Then_TheConvertedValueFillsZero()
    {
        var manager = Danish();

        Request(null, "Status: {0}", new FakeConversion(_ => new LocalizableText(OwnDomain, "Status", "Working…"))).Translate(manager, WithValue(1), null).Should().Be("Status: Arbejder…");
        Request(null, "Status: {0}", new FakeConversion(_ => "Open")).Translate(manager, WithValue(1), null).Should().Be("Status: Open");
        Request(null, "Status: {0}", new FakeConversion(_ => DayOfWeek.Monday)).Translate(manager, WithValue(1), null).Should().Be("Status: Monday");
        Request(null, "Status: {0}", new FakeConversion(_ => manager.Text(OwnDomain, "Open"))).Translate(manager, WithValue(1), null).Should().Be("Status: Åbn");
    }

    [Test]
    public void Translate_When_TheValueIsNotShown_Then_TheConverterIsNotCalled()
    {
        var conversion = new FakeConversion(_ => "Open");
        var arguments = new object?[ArgumentInput.ArgumentCount];
        arguments[0] = "Carol";
        arguments[1] = "Dave";
        var input = new ArgumentInput(1, true, arguments, null, false, Array.Empty<KeyValuePair<string, object?>>(), null);

        Request(null, "Status: {0}", conversion).Translate(Danish(), input, null).Should().Be("Status: Carol");
        Request(null, "Status: {1}", conversion).Translate(Danish(), input, null).Should().Be("Status: Dave");
        Request(null, "Plain", conversion).Translate(Danish(), input, null).Should().Be("Plain");
        conversion.Calls.Should().BeEmpty();
    }

    [Test]
    public void Translate_When_TheConverterThrows_Then_ItIsTracedAndTheValueShowsAsNothing()
    {
        using var trace = new TraceRecorder("ConverterThrowsProbe");
        var conversion = new FakeConversion(_ => throw new InvalidCastException("ConverterThrowsProbe"));

        Request(null, string.Empty, conversion).Translate(Danish(), WithValue(1), null).Should().BeEmpty();
        Request(null, "Status: {0}", conversion).Translate(Danish(), WithValue(1), null).Should().Be("Status: ");
        trace.Messages.Should().HaveCount(2).And.AllSatisfy(x => x.Should().Contain("the Converter FakeConversion of {Localize").And.Contain("threw InvalidCastException"));
    }

    [Test]
    public void Translate_When_TheConverterFailsAgain_Then_OnlyTheFirstErrorOfEachTypeOfAConverterAndATextIsTraced()
    {
        using var trace = new TraceRecorder("ConverterAgainProbe");
        Func<object?, object?> fail = value => value is string ? throw new FormatException("ConverterAgainProbe " + value) : throw new InvalidCastException("ConverterAgainProbe " + value);
        var converter = new object();
        var manager = Danish();

        for (var value = 0; value < 5; value++)
        {
            // Each row of a list has a request of its own.
            Request(null, "Row: {0}", new FakeConversion(fail, null, converter)).Translate(manager, WithValue(value), null).Should().Be("Row: ");
        }

        trace.Messages.Should().ContainSingle().Which.Should().Contain("ConverterAgainProbe 0; the value shows as nothing. The same kind of error of this converter and text is not traced again.");
        Request(null, "Row: {0}", new FakeConversion(fail, null, converter)).Translate(manager, WithValue("a"), null);
        Request("Menu", "Row: {0}", new FakeConversion(fail, null, converter)).Translate(manager, WithValue(1), null);
        Request(null, "Other row: {0}", new FakeConversion(fail, null, converter)).Translate(manager, WithValue(1), null);
        Request(null, "Row: {0}", new FakeConversion(fail)).Translate(manager, WithValue(1), null);
        trace.Messages.Should().HaveCount(5);
    }

    [Test]
    public void Translate_When_TheConverterReturnsAnError_Then_ItsValueIsShownAndTheErrorIsTraced()
    {
        using var trace = new TraceRecorder("ConverterReturnsProbe");
        var withValue = new FakeConversion(_ => "Open") { GetError = _ => new InvalidCastException("ConverterReturnsProbe") };
        var withoutValue = new FakeConversion(_ => null) { GetError = _ => new InvalidCastException("ConverterReturnsProbe") };

        Request(null, string.Empty, withValue).Translate(Danish(), WithValue(1), null).Should().Be("Åbn");
        Request(null, string.Empty, withoutValue).Translate(Danish(), WithValue(1), null).Should().BeEmpty();
        trace.Messages.Should().HaveCount(2);
        trace.Messages[0].Should().Contain("returned the error InvalidCastException: ConverterReturnsProbe; the value it returned with the error is shown.");
        trace.Messages[1].Should().Contain("returned the error InvalidCastException: ConverterReturnsProbe; the value shows as nothing.");
    }

    [Test]
    public void Translate_When_TheValueIsALocalizableTextWithoutAConverter_Then_ItIsTranslatedInItsOwnDomainAndContext()
    {
        var text = new LocalizableText(OwnDomain, "Status", "Working…");

        Request("Ignored", string.Empty, null).Translate(Danish(), WithValue(text), null).Should().Be("Arbejder…");
        Request(null, "Status: {0}", null).Translate(Danish(), WithValue(text), null).Should().Be("Status: Arbejder…");
    }

    [Test]
    public void Equals_When_TheConverterAndParameterAreTheSame_Then_TheConversionsAreEqual()
    {
        var converter = new object();
        var first = new FakeConversion(_ => null, "Short", converter);

        first.Should().Be(new FakeConversion(_ => null, "Short", converter));
        first.GetHashCode().Should().Be(new FakeConversion(_ => null, "Short", converter).GetHashCode());
        first.Should().NotBe(new FakeConversion(_ => null, "Long", converter));
        first.Should().NotBe(new FakeConversion(_ => null, "Short", new object()));
    }

    private static LocalizationRequest Request(string? context, string text, XamlValueConversion? conversion)
    {
        return new LocalizationRequest(ExtensionDomain, context, text, null, null, null, conversion);
    }

    private static LocalizationManager Danish()
    {
        var own = new DictionaryCatalogSource().Add("da", "Open", "Åbn").AddParticular("da", "Status", "Working…", "Arbejder…").Add("de", "Open", "Öffnen");
        var extension = new DictionaryCatalogSource().Add("da", "Open", "Åbn").AddParticular("da", "Menu", "Open", "Åbn (menu)").Add("da", "Status: {0}", "Status: {0}");
        return new LocalizationManager(CultureInfo.GetCultureInfo("da"), new Dictionary<string, ICatalogSource> { [OwnDomain] = own, [ExtensionDomain] = extension });
    }

    private static ArgumentInput WithValue(object? value)
    {
        return new ArgumentInput(value, true, new object?[ArgumentInput.ArgumentCount], null, false, Array.Empty<KeyValuePair<string, object?>>(), null);
    }

    /// <summary>
    /// A converter that records its calls and returns what a function gives.
    /// </summary>
    private sealed class FakeConversion : XamlValueConversion
    {
        private readonly Func<object?, object?> convert;

        public FakeConversion(Func<object?, object?> convert, object? parameter = null, object? converter = null)
            : base(converter ?? new object(), parameter)
        {
            this.convert = convert;
        }

        public List<(object? Value, string Culture, object? Parameter)> Calls { get; } = new List<(object? Value, string Culture, object? Parameter)>();

        public Func<object?, Exception?> GetError { get; init; } = static _ => null;

        public override object? Convert(object? value, CultureInfo culture, out Exception? error)
        {
            this.Calls.Add((value, culture.Name, this.Parameter));
            error = this.GetError(value);
            return this.convert(value);
        }

        public override string ToString()
        {
            return nameof(FakeConversion);
        }
    }
}
