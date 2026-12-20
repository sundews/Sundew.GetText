// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralTest.cs" company="Sundews">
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
/// {sgt:Plural}: its count, by Count= or by sgt:Localizations.Count.
/// </summary>
public class PluralTest
{
    [Test]
    public void Run_When_CountNamesAnArgument_Then_TheEntryHasThePluralTextAndNoDiagnostic()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <TextBlock Text="{sgt:Plural Text='{Done} of {Total} file', PluralText='{Done} of {Total} files', Count=Total}"
                       sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" sgt:Localizations.Argument1="{x:Bind ViewModel.Total}" />
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.CompileDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.CompileDiagnostics));
        result.ArgumentNames.Should().Contain("Register(root, null, \"{Done} of {Total} file\", \"{Done} of {Total} files\", null, new string?[] { \"Done\", \"Total\" }, null);");
    }

    [Test]
    public void Run_When_TheCountIsAttached_Then_ItsDerivedNameFillsTheHole()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <TextBlock Text="{sgt:Plural Text='One file', PluralText='{FileCount} files'}" sgt:Localizations.Count="{x:Bind ViewModel.FileCount, Mode=OneWay}" />
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.ArgumentNames.Should().Contain("Register(root, null, \"One file\", \"{FileCount} files\", null, new string?[] {  }, \"FileCount\");");
    }

    [Test]
    public void Run_When_APluralHasNoCount_Then_SGT3011IsReported()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <StackPanel>
                <TextBlock Text="{sgt:Plural Text='One file', PluralText='Many files'}" />
                <TextBlock Text="{sgt:Plural Text='{Done} file', PluralText='{Done} files', Count=Total}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" />
            </StackPanel>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3011", "SGT3011");
        result.GeneratorDiagnostics.Last().GetMessage().Should().Contain("Count='Total', which names no argument");
    }

    [Test]
    public void Run_When_APluralHasANullText_Then_NothingIsReportedAndTheEntryIsUnchanged()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <StackPanel>
                <TextBlock Text="{sgt:Plural Text='One file', PluralText='{FileCount} files', NullText='No files yet'}" sgt:Localizations.Count="{x:Bind ViewModel.FileCount, Mode=OneWay}" />
                <TextBlock Text="{sgt:Plural Text='One file', PluralText='Many files', NullText='', Context=Disk}" sgt:Localizations.Count="{x:Bind ViewModel.FileCount, Mode=OneWay}" />
            </StackPanel>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.CompileDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.CompileDiagnostics));
        result.ArgumentNames.Should().Contain("Register(root, null, \"One file\", \"{FileCount} files\", null, new string?[] {  }, \"FileCount\");");
    }

    [Test]
    public void Run_When_TheNullTextHasBracesOrABinding_Then_SGT3018OrSGT3009IsReported()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <StackPanel>
                <TextBlock Text="{sgt:Plural Text='One file', PluralText='{FileCount} files', NullText='{}{FileCount} files'}" sgt:Localizations.Count="{x:Bind ViewModel.FileCount, Mode=OneWay}" />
                <TextBlock Text="{sgt:Plural Text='One file', PluralText='Many files', NullText={x:Bind ViewModel.UserName}}" sgt:Localizations.Count="{x:Bind ViewModel.FileCount, Mode=OneWay}" />
            </StackPanel>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal(new[] { "SGT3018", "SGT3009" }, WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.First().GetMessage().Should().Be("NullText '{FileCount} files' of 'One file'/'{FileCount} files' has braces, which it shows as written: a NullText is a plain text, translated but never formatted, because there is no count to show");
    }
}
