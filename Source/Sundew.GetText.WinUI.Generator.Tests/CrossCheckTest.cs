// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CrossCheckTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Tests;

using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.WinUI.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The generator reads the names of a text as the run time does: every name LocalizationManager.GetArgumentNames finds is in the table.
/// </summary>
public class CrossCheckTest
{
    [Test]
    [Arguments("{Done} of {Total} files", null)]
    [Arguments("{Total:N0} left, {Done,5} done", null)]
    [Arguments("{Done} file of {Total}", "{Done} files of {Total}")]
    [Arguments("{{literal}} {Done}", null)]
    public void Run_When_ATextIsRegistered_Then_EveryNameTheRunTimeReadsIsInTheEntry(string text, string? pluralText)
    {
        var runTimeNames = LocalizationManager.GetArgumentNames(text, pluralText);
        var arguments = string.Join(" ", runTimeNames.Select((x, i) => "sgt:Localizations.Argument" + i + "=\"{x:Bind ViewModel." + x + "}\""));
        var extension = pluralText is null
            ? "{sgt:Localize Text='" + text.Replace("{", "\\{").Replace("}", "\\}") + "'}"
            : "{sgt:Plural Text='" + text.Replace("{", "\\{").Replace("}", "\\}") + "', PluralText='" + pluralText.Replace("{", "\\{").Replace("}", "\\}") + "', Count=Total}";
        var project = new WinUITestProject().AddPage("Main", "<TextBlock Text=\"" + extension + "\" " + arguments + " />");

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        var entry = result.Result.Roots.Single().Entries.Single();
        entry.Text.Should().Be(text);
        entry.PluralText.Should().Be(pluralText);
        entry.Names.Should().Equal(runTimeNames);
    }
}
