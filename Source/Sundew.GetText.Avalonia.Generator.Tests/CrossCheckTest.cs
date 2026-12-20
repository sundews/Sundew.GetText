// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CrossCheckTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Generator.Tests;

using AwesomeAssertions;
using Sundew.GetText.Internal;
using Sundew.GetText.WinUI.Generator.Xaml;
using TUnit.Core;

/// <summary>
/// The shared rule for argument names (BindingPathName, used by the WPF and Avalonia generators and run times) names every path as the
/// WinUI generator's ArgumentNameDeriver does, so one XAML text gets the same names on all three platforms.
/// </summary>
public class CrossCheckTest
{
    [Test]
    [Arguments("Done")]
    [Arguments("Sub.Total")]
    [Arguments("ViewModel.Items.Count")]
    [Arguments("(Grid.Row).Total")]
    [Arguments("_private")]
    [Arguments("Ünïcode")]
    [Arguments("")]
    [Arguments(null)]
    [Arguments("!IsOn")]
    [Arguments("Items[0]")]
    [Arguments("Items[0].Name")]
    [Arguments("(Grid.Row)")]
    [Arguments("Format(Total)")]
    [Arguments("Sub.1st")]
    [Arguments("Sub.")]
    public void Derive_When_APathIsGiven_Then_TheNameIsTheOneWinUIDerives(string? path)
    {
        var name = BindingPathName.Derive(path, out var error);
        var winUIName = ArgumentNameDeriver.Derive(path, "{Binding}", out var winUIError);

        name.Should().Be(winUIName);
        (error is null).Should().Be(winUIError is null);
    }

    [Test]
    [Arguments("Done^", "Done")]
    [Arguments("Task^.Done", "Done")]
    [Arguments("Sub.Total", "Sub.Total")]
    [Arguments("!IsOn", "!IsOn")]
    [Arguments("!!IsOn", "!!IsOn")]
    [Arguments("$parent[Window].Title", "$parent[Window].Title")]
    [Arguments("#box.Text", "#box.Text")]
    public void DeriveAvalonia_When_APathStreams_Then_TheNameIsTheOneOfThePathWithoutTheStreamOperator(string path, string withoutStreams)
    {
        var name = BindingPathName.DeriveAvalonia(path, out var error);

        name.Should().Be(BindingPathName.Derive(withoutStreams, out var expectedError));
        (error is null).Should().Be(expectedError is null);
    }
}
