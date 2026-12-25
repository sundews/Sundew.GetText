// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationRequestTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Tests;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using AwesomeAssertions;
using Sundew.GetText.Internal;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// What {sgt:Localize} and {sgt:Plural} show, without catalogs (the msgid is the translation).
/// </summary>
public class LocalizationRequestTest
{
    private static readonly LocalizationManager Manager = new LocalizationManager(CultureInfo.InvariantCulture);

    [Test]
    public void Translate_When_TheTableNamesTheArguments_Then_TheNamedTextIsFormatted()
    {
        var request = new LocalizationRequest("Probe", null, "{Done} of {Total} files", null, null);

        request.Translate(Manager, Input(new object?[] { 7, 2 }), new ArgumentNameEntry(new[] { "Total", "Done" }, null)).Should().Be("2 of 7 files");
    }

    [Test]
    public void Translate_When_ThePluralIsCountedByAnArgument_Then_ThePluralFormFollowsIt()
    {
        var request = new LocalizationRequest("Probe", null, "{Done} of {Total} file", "{Done} of {Total} files", "Total");
        var entry = new ArgumentNameEntry(new[] { "Done", "Total" }, null);

        request.Translate(Manager, Input(new object?[] { 1, 1 }), entry).Should().Be("1 of 1 file");
        request.Translate(Manager, Input(new object?[] { 1, 3 }), entry).Should().Be("1 of 3 files");
    }

    [Test]
    public void Translate_When_TheTranslationWritesAFormat_Then_ItWins()
    {
        var catalog = new DictionaryCatalogSource()
            .Add("da", "{Total} pages", "{Total:N3} sider")
            .Add("da", "{0:N1} pages", "{0,8} sider")
            .Add("da", "{Count} file", "{Count} fil", "{Count:N2} filer")
            .Add("da", "{0:N0} file", "{0} fil", "{0:Q} filer");
        var manager = new LocalizationManager(CultureInfo.GetCultureInfo("da"), new Dictionary<string, ICatalogSource> { ["Probe"] = catalog });
        var total = Input(new object?[] { 7 });

        new LocalizationRequest("Probe", null, "{Total:N1} pages", null, null).Translate(manager, total, new ArgumentNameEntry(new[] { "Total" }, null)).Should().Be("7,000 sider");
        new LocalizationRequest("Probe", null, "{0:N1} pages", null, null).Translate(manager, total, null).Should().Be("     7,0 sider");
        new LocalizationRequest("Probe", null, "{Count:N0} file", "{Count:N0} files", null).Translate(manager, WithCount(1200), new ArgumentNameEntry(Array.Empty<string>(), "Count")).Should().Be("1.200,00 filer");
        new LocalizationRequest("Probe", null, "{0:N0} file", "{0:N0} files", null).Translate(manager, WithCount(1200), null).Should().Be("1.200 filer");
    }

    [Test]
    public void Translate_When_APluralHasNoCount_Then_ItIsEmpty()
    {
        var request = new LocalizationRequest("Probe", null, "One file", "Many files", null);

        request.Translate(Manager, ArgumentInput.Empty, null).Should().BeEmpty();
    }

    [Test]
    [Arguments(null)]
    [Arguments(2.5)]
    [Arguments("two")]
    public void Translate_When_TheCountIsNullOrNotWhole_Then_NumberedAndNamedPluralsAreEmpty(object? count)
    {
        var numbered = new LocalizationRequest("Probe", null, "{0} file", "{0} files", null);
        var named = new LocalizationRequest("Probe", null, "{FileCount} file", "{FileCount} files", null);
        var countedByName = new LocalizationRequest("Probe", null, "{Done} of {Total} file", "{Done} of {Total} files", "Total");
        var input = WithCount(count);

        numbered.Translate(Manager, input, null).Should().BeEmpty();
        named.Translate(Manager, input, new ArgumentNameEntry(Array.Empty<string>(), "FileCount")).Should().BeEmpty();
        countedByName.Translate(Manager, Input(new object?[] { 1, count }), new ArgumentNameEntry(new[] { "Done", "Total" }, null)).Should().BeEmpty();
    }

    [Test]
    public void Translate_When_TheCountIsNullAndThereIsANullText_Then_ItShowsAsWrittenAndTheCountBringsThePluralBack()
    {
        var request = new LocalizationRequest("Probe", null, "{FileCount} file", "{FileCount} files", null, "No {FileCount} yet");
        var entry = new ArgumentNameEntry(Array.Empty<string>(), "FileCount");

        request.NullText.Should().Be("No {FileCount} yet");
        request.Translate(Manager, WithCount(null), entry).Should().Be("No {FileCount} yet");
        request.Translate(Manager, ArgumentInput.Empty, entry).Should().Be("No {FileCount} yet");
        request.Translate(Manager, WithCount(4), entry).Should().Be("4 files");
        request.Translate(Manager, WithCount(1.5m), entry).Should().Be("No {FileCount} yet");
    }

    [Test]
    public void Translate_When_TheNullTextIsEmpty_Then_ThePluralIsEmpty()
    {
        var request = new LocalizationRequest("Probe", "Disk", "One file", "Many files", null, string.Empty);

        request.NullText.Should().BeNull();
        request.Translate(Manager, WithCount(null), null).Should().BeEmpty();
    }

    [Test]
    public void Translate_When_ANumberedHoleHasNoValue_Then_ItIsEmpty()
    {
        // What sgx's SGX0018 says the run time shows: Localizations.ReadInput gives null for each ArgumentN that is not set.
        var request = new LocalizationRequest("Probe", null, "Plain {0} no args", null, null);

        request.Translate(Manager, Input(Array.Empty<object?>()), null).Should().Be("Plain  no args");
    }

    [Test]
    public void Translate_When_ANumberedHoleFrom10OnHasNoValue_Then_ItStaysRaw()
    {
        // What sgx's SGX0018 says: there are ArgumentInput.ArgumentCount numbered slots, so {10} has no slot and shows raw.
        var request = new LocalizationRequest("Probe", null, "Item {10} and {0}", null, null);

        request.Translate(Manager, Input(Array.Empty<object?>()), null).Should().Be("Item {10} and ");
    }

    [Test]
    public void Translate_When_TheCountIsAWholeNumberOfAWideType_Then_ItCounts()
    {
        var request = new LocalizationRequest("Probe", null, "{0} file", "{0} files", null, "No count");

        request.Translate(Manager, WithCount((Int128)3), null).Should().Be("3 files");
        request.Translate(Manager, WithCount(new System.Numerics.BigInteger(1)), null).Should().Be("1 file");
        request.Translate(Manager, WithCount((Half)2), null).Should().Be("2 files");
        request.Translate(Manager, WithCount((nint)4), null).Should().Be("4 files");
        request.Translate(Manager, WithCount(ulong.MaxValue), null).Should().Be("No count");
    }

    [Test]
    public void Translate_When_TheArgumentThatCountsHasNoValue_Then_TheNullTextShowsAndNothingIsTraced()
    {
        // Count=Total where no value has the name Total: ArgumentAssembler gives the raw hole, which is no count, not a count that is
        // not a whole number.
        var request = new LocalizationRequest("Probe", null, "{Done} of {Total} file", "{Done} of {Total} files", "Total", "No total for the trace probe");
        var recorder = new Recorder("No total for the trace probe");
        Trace.Listeners.Add(recorder);
        try
        {
            request.Translate(Manager, Input(new object?[] { 1 }), new ArgumentNameEntry(new[] { "Done" }, null)).Should().Be("No total for the trace probe");
            request.Translate(Manager, Input(new object?[] { 1, "many" }), new ArgumentNameEntry(new[] { "Done", "Total" }, null)).Should().Be("No total for the trace probe");
        }
        finally
        {
            Trace.Listeners.Remove(recorder);
        }

        recorder.Messages.Should().ContainSingle().Which.Should().Contain("System.String 'many', which is not a whole number");
    }

    [Test]
    public void Translate_When_ANumberedPluralHasNoArguments_Then_TheCountIsHole0()
    {
        var request = new LocalizationRequest("Probe", null, "{0} file", "{0} files", null);
        var input = new ArgumentInput(null, false, new object?[ArgumentInput.ArgumentCount], 3, true, Array.Empty<KeyValuePair<string, object?>>(), null);

        request.Translate(Manager, input, null).Should().Be("3 files");
    }

    [Test]
    public void Translate_When_TheTextIsEmpty_Then_TheValueIsShown()
    {
        var request = new LocalizationRequest("Probe", null, string.Empty, null, null);

        request.Translate(Manager, new ArgumentInput(12.5, true, new object?[ArgumentInput.ArgumentCount], null, false, Array.Empty<KeyValuePair<string, object?>>(), null), null).Should().Be("12.5");
        request.Translate(Manager, ArgumentInput.Empty, null).Should().BeEmpty();
    }

    [Test]
    public void Translate_When_ANameHasNoValue_Then_TheHoleStaysRawAndNothingThrows()
    {
        var request = new LocalizationRequest("Probe", null, "{Done} of {Total} files", null, null);

        request.Translate(Manager, ArgumentInput.Empty, null).Should().Be("{Done} of {Total} files");
    }

    private static ArgumentInput WithCount(object? count)
    {
        return new ArgumentInput(null, false, new object?[ArgumentInput.ArgumentCount], count, true, Array.Empty<KeyValuePair<string, object?>>(), null);
    }

    private static ArgumentInput Input(object?[] arguments)
    {
        var all = new object?[ArgumentInput.ArgumentCount];
        arguments.CopyTo(all, 0);
        return new ArgumentInput(null, false, all, null, false, Array.Empty<KeyValuePair<string, object?>>(), null);
    }

    /// <summary>
    /// Records the trace lines that contain a text.
    /// </summary>
    private sealed class Recorder : TraceListener
    {
        private readonly string filter;

        public Recorder(string filter)
        {
            this.filter = filter;
        }

        public List<string> Messages { get; } = new List<string>();

        public override void Write(string? message)
        {
        }

        public override void WriteLine(string? message)
        {
            if (message != null && message.Contains(this.filter, StringComparison.Ordinal))
            {
                lock (this.Messages)
                {
                    this.Messages.Add(message);
                }
            }
        }
    }
}
