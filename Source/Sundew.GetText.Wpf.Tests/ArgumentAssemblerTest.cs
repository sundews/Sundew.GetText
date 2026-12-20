// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ArgumentAssemblerTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests;

using System;
using System.Collections.Generic;
using System.Globalization;
using AwesomeAssertions;
using Sundew.GetText.Internal;
using TUnit.Core;

/// <summary>
/// The shared translation rules with the argument arrays WPF passes, which are as long as the arguments given (spec F19).
/// </summary>
public class ArgumentAssemblerTest
{
    [Test]
    public void GetArgument_When_ThereAreNoArgumentsAndAValue_Then_HoleZeroIsTheValue()
    {
        var input = new ArgumentInput("Carol", true, Array.Empty<object?>(), null, false, Array.Empty<KeyValuePair<string, object?>>(), null);

        ArgumentAssembler.GetArgument("0", input, null).Should().Be("Carol");
    }

    [Test]
    public void GetArgument_When_ThereAreNoArgumentsAndNoValue_Then_TheHoleIsRaw()
    {
        var input = new ArgumentInput(null, false, Array.Empty<object?>(), null, false, Array.Empty<KeyValuePair<string, object?>>(), null);

        ArgumentAssembler.GetArgument("0", input, null).Should().Be("{0}");
        ArgumentAssembler.GetArgument("Who", input, null).Should().Be("{Who}");
    }

    [Test]
    public void Translate_When_ThereAreNoArgumentsAndAValue_Then_TheValueIsFormatted()
    {
        var request = new LocalizationRequest("Probe", null, "Status: {0}", null, null);
        var input = new ArgumentInput(12.5, true, Array.Empty<object?>(), null, false, Array.Empty<KeyValuePair<string, object?>>(), null);

        request.Translate(new LocalizationManager(CultureInfo.InvariantCulture), input, null).Should().Be("Status: 12.5");
    }
}
