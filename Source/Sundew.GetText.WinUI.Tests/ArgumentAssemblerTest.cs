// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ArgumentAssemblerTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Tests;

using System.Collections.Generic;
using AwesomeAssertions;
using Sundew.GetText.Internal;
using TUnit.Core;

/// <summary>
/// How the values of an element become the arguments of a text.
/// </summary>
public class ArgumentAssemblerTest
{
    [Test]
    public void Assemble_When_TheTableNamesTheArguments_Then_TheyFollowTheNamesOfTheText()
    {
        var input = Input(new object?[] { 7, 2 });
        var entry = new ArgumentNameEntry(new[] { "Total", "Done" }, null);

        ArgumentAssembler.Assemble(LocalizationManager.GetArgumentNames("{Done} of {Total}", null), input, entry).Should().Equal(2, 7);
    }

    [Test]
    public void Assemble_When_NoValueHasAName_Then_TheHoleStaysRaw()
    {
        var input = Input(new object?[] { 7 });
        var entry = new ArgumentNameEntry(new[] { "Total" }, null);

        ArgumentAssembler.Assemble(new[] { "Done", "Total" }, input, entry).Should().Equal("{Done}", 7);
        ArgumentAssembler.Assemble(new[] { "Done" }, input, null).Should().Equal("{Done}");
    }

    [Test]
    public void Assemble_When_TheElementFormNamesAValue_Then_ItBeatsTheTable()
    {
        var input = Input(new object?[] { 7, 2 }, new KeyValuePair<string, object?>("Done", 5));
        var entry = new ArgumentNameEntry(new[] { "Total", "Done" }, null);

        ArgumentAssembler.Assemble(new[] { "Done", "Total" }, input, entry).Should().Equal(5, 7);
    }

    [Test]
    public void Assemble_When_TheTextIsNumbered_Then_ArgumentNIsHoleN()
    {
        var input = Input(new object?[] { "a", "b" });

        ArgumentAssembler.Assemble(new[] { "0", "1" }, input, null).Should().Equal("a", "b");
        ArgumentAssembler.Assemble(new[] { "0 ", "01" }, input, null).Should().Equal("a", "b");
    }

    [Test]
    public void Assemble_When_ValueIsSetAndArgument0IsNot_Then_ValueIsHole0()
    {
        var input = new ArgumentInput("Ready", true, new object?[ArgumentInput.ArgumentCount], null, false, new KeyValuePair<string, object?>[0], null);

        ArgumentAssembler.Assemble(new[] { "0" }, input, null).Should().Equal("Ready");
    }

    [Test]
    public void GetArgument_When_TheCountIsNamed_Then_TheCountFillsTheHole()
    {
        var input = new ArgumentInput(null, false, new object?[ArgumentInput.ArgumentCount], 3, true, new KeyValuePair<string, object?>[0], null);
        var entry = new ArgumentNameEntry(new string?[0], "FileCount");

        ArgumentAssembler.GetArgument("FileCount", input, entry).Should().Be(3);
    }

    [Test]
    public void TakesValue_When_ZeroHasNoOtherValue_Then_TheValueIsShown()
    {
        var withValue = new ArgumentInput("Ready", true, new object?[ArgumentInput.ArgumentCount], null, false, new KeyValuePair<string, object?>[0], null);
        var withoutValue = new ArgumentInput(null, false, new object?[ArgumentInput.ArgumentCount], null, false, new KeyValuePair<string, object?>[0], null);
        var arguments = new object?[ArgumentInput.ArgumentCount];
        arguments[0] = "Carol";
        var withArgument0 = new ArgumentInput("Ready", true, arguments, null, false, new KeyValuePair<string, object?>[0], null);
        var withNamedZero = new ArgumentInput("Ready", true, new object?[ArgumentInput.ArgumentCount], null, false, new[] { new KeyValuePair<string, object?>("0", "Dave") }, null);

        ArgumentAssembler.TakesValue(new[] { "0" }, withValue, null).Should().BeTrue();
        ArgumentAssembler.TakesValue(new[] { "1", "0" }, withValue, null).Should().BeTrue();
        ArgumentAssembler.TakesValue(new[] { "0" }, withoutValue, null).Should().BeFalse();
        ArgumentAssembler.TakesValue(new[] { "0" }, withArgument0, null).Should().BeFalse();
        ArgumentAssembler.TakesValue(new[] { "0" }, withNamedZero, null).Should().BeFalse();
        ArgumentAssembler.TakesValue(new[] { "1" }, withValue, null).Should().BeFalse();
        ArgumentAssembler.TakesValue(new[] { "Status" }, withValue, null).Should().BeFalse();
    }

    private static ArgumentInput Input(object?[] arguments, params KeyValuePair<string, object?>[] named)
    {
        var all = new object?[ArgumentInput.ArgumentCount];
        arguments.CopyTo(all, 0);
        return new ArgumentInput(null, false, all, null, false, named, null);
    }
}
