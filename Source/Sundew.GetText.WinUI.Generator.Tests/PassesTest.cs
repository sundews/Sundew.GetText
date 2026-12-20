// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PassesTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Tests;

using AwesomeAssertions;
using Sundew.GetText.WinUI.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// WinUI compiles the C# twice: sources in both passes, diagnostics only in CoreCompile.
/// </summary>
public class PassesTest
{
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public void Run_When_TheXamlTypeInfoTreeIsEmptyOrNot_Then_DiagnosticsAreReportedOnlyOutsidePass1ButSourcesAlways(bool xamlPass1)
    {
        const string Body = """
            <StackPanel>
                <TextBlock Text="{sgt:Localize Text='{Done} of {Total}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" />
                <TextBlock Text="{sgt:Localize Text='{Done}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" />
            </StackPanel>
            """;
        var project = new WinUITestProject { XamlPass1 = xamlPass1 }.AsLibrary().AddPage("Main", Body, "xmlns:l=\"using:Probe.Library\"");

        var result = WinUIGeneratorHarness.Run(project);

        result.Result.Facts.IsXamlPass1.Should().Be(xamlPass1);
        if (xamlPass1)
        {
            result.GeneratorDiagnostics.Should().BeEmpty();
        }
        else
        {
            result.Ids.Should().BeEquivalentTo("SGT3002", "SGT3010", "SGT3010");
        }

        result.Sources.Keys.Should().BeEquivalentTo("Sundew.GetText.WinUI.LocalizableProperties.g.cs", "Sundew.GetText.WinUI.ArgumentNames.g.cs", "Sundew.GetText.WinUI.Extensions.g.cs");
        result.CompileDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.CompileDiagnostics));
    }

    [Test]
    [Arguments("true", true)]
    [Arguments("false", false)]
    public void Run_When_ThePassesAreMarked_Then_TheMarkDecidesWhateverTheXamlTypeInfoTreeLooksLike(string preCompile, bool expectedPass1)
    {
        const string Body = """<TextBlock Text="{sgt:Localize Text='{Done}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" />""";
        var project = new WinUITestProject { XamlPass1 = !expectedPass1 }.AddPage("Main", Body);
        project.Properties["SundewGetTextXamlPreCompile"] = preCompile;

        var result = WinUIGeneratorHarness.Run(project);

        result.Result.Facts.IsXamlPass1.Should().Be(expectedPass1);
        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public void Run_When_ThePassesAreNotMarked_Then_TheEmptyXamlTypeInfoTreeTellsPass1(bool xamlPass1)
    {
        var project = new WinUITestProject { XamlPass1 = xamlPass1 }.AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{Done}'}" />""");
        project.Properties.Remove("SundewGetTextXamlPasses");

        var result = WinUIGeneratorHarness.Run(project);

        result.Result.Facts.IsXamlPass1.Should().Be(xamlPass1);
        result.Ids.Should().Equal(xamlPass1 ? System.Array.Empty<string>() : new[] { "SGT3002" });
    }
}
