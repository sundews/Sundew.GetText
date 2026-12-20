// --------------------------------------------------------------------------------------------------------------------
// <copyright file="BindingSourceTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Tests;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.WinUI.Generator.Tests.Infrastructure;
using Sundew.GetText.WinUI.Generator.Xaml;
using TUnit.Core;

/// <summary>
/// SGT3016 on WinUI: the Source of a binding is translated without an element, so the element's count, arguments and Value never reach it
/// (proven by the WinUI tester's P11 checks).
/// </summary>
public class BindingSourceTest
{
    [Test]
    public void Run_When_APluralIsTheSourceOfABinding_Then_SGT3016SaysTheElementsCountNeverReachesIt()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <TextBlock Text="{Binding Source={sgt:Plural Text='One file', PluralText='Many files'}}" sgt:Localizations.Count="{x:Bind ViewModel.Count}" />
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3016");
        var diagnostic = result.GeneratorDiagnostics.Single();
        diagnostic.Severity.Should().Be(Microsoft.CodeAnalysis.DiagnosticSeverity.Warning);
        diagnostic.GetMessage().Should().Be(
            "{Binding Source={Plural ...}} with 'One file'/'Many files' gets no count: on WinUI the Source of a binding has no element, so the sgt:Localizations values of <TextBlock> never reach it "
            + "and it shows nothing, or its NullText, whatever the count; set the property to {Plural ...} itself, which reads the element's values");
        diagnostic.Location.GetLineSpan().Path.Should().Be("C:/Probe/Views/Main.xaml");
        diagnostic.Location.GetLineSpan().StartLinePosition.Line.Should().Be(4);
        result.Result.Roots.Should().BeEmpty();
    }

    [Test]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Plural Text='\{0} file', PluralText='\{0} files', NullText='No count yet'}}" sgt:Localizations.Count="{x:Bind ViewModel.Count, Mode=OneWay}" />""", "'{0} file'/'{0} files' gets no count:", "its NullText, whatever the count")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Plural Text='\{0} file in {1}', PluralText='\{0} files in {1}'}}" sgt:Localizations.Count="{x:Bind ViewModel.Count}" sgt:Localizations.Argument1="{x:Bind ViewModel.Folder}" />""", "'{0} file in {1}'/'{0} files in {1}' gets no count or arguments", "its NullText, whatever the count")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Plural Text='\{Count} file', PluralText='\{Count} files'}}" sgt:Localizations.Count="{x:Bind ViewModel.Count}" />""", "'{Count} file'/'{Count} files' gets no count:", "its NullText, whatever the count")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Plural Text='\{Total} file', PluralText='\{Total} files', Count=Total}}" sgt:Localizations.Argument0="{x:Bind ViewModel.Total}" />""", "'{Total} file'/'{Total} files' gets no count:", "its NullText, whatever the count")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Plural Text={StaticResource OneFile}, PluralText='Many files'}}" sgt:Localizations.Count="{x:Bind ViewModel.Count}" />""", "{Binding Source={Plural ...}} with a Text from a markup extension gets no count:", "its NullText, whatever the count")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Plural Text=Rock 'n roll, PluralText=Rock 'n rolls}}" sgt:Localizations.Count="{x:Bind ViewModel.Count}" />""", "'Rock 'n roll'/'Rock 'n rolls' gets no count:", "its NullText, whatever the count")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Plural Text='{Done} of {Total} file', PluralText='{Done} of {Total} files', Count=Total}}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" sgt:Localizations.Argument1="{x:Bind ViewModel.Total}" />""", "gets no count or arguments", "its NullText, whatever the count")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Plural Text='One file', PluralText='Many files'}}" />""", "'One file'/'Many files' gets no count:", "its NullText, whatever the count")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize Text='Signed in as {0}'}}" sgt:Localizations.Argument0="{x:Bind ViewModel.UserName}" />""", "'Signed in as {0}' gets no arguments", "{0} shows empty;")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize Text='{}{0} of {1} files'}}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" sgt:Localizations.Argument1="{x:Bind ViewModel.Total}" />""", "'{0} of {1} files' gets no arguments", "{0}, {1} show empty;")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize Text='\{Done} of {Total} files'}, Path=Value}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" sgt:Localizations.Argument1="{x:Bind ViewModel.Total}" />""", "'{Done} of {Total} files' gets no arguments", "{Done}, {Total} show as written;")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize Text='Hello {Name}', Context=Greeting}}"><sgt:Localizations.Arguments><sgt:Arg Name="Name" Value="{x:Bind ViewModel.UserName}" /></sgt:Localizations.Arguments></TextBlock>""", "'Hello {Name}' (Context 'Greeting') gets no arguments", "{Name} shows as written;")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize}}" sgt:Localizations.Value="{x:Bind ViewModel.Status}" />""", "{Binding Source={Localize ...}} without a Text gets no Value", "and it shows nothing;")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize Context=Short}}" sgt:Localizations.Value="{x:Bind ViewModel.Status}" />""", "without a Text gets no Value", "and it shows nothing;")]
    public void Run_When_ATranslationSourceNeedsValuesOfTheElement_Then_SGT3016SaysWhatItGetsNone(string element, string expectedStart, string expectedConsequence)
    {
        var project = new WinUITestProject().AddPage("Main", element);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal(new[] { "SGT3016" }, WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage().Should().Contain(expectedStart).And.Contain(expectedConsequence).And.Contain("<TextBlock>");
    }

    [Test]
    public void TryParse_When_ANestedExtensionHasQuotedEscapesCommasAndBraces_Then_TheNestedValueKeepsThemForItsOwnParse()
    {
        var parsed = MarkupExtensionSyntax.TryParse("{Binding Source={sgt:Plural Text='\\{0} file, or {1}', PluralText=\"\\{0} files}\"}, Path=Value}", out var outer, out var error);

        parsed.Should().BeTrue(error);
        outer!.Get("Source").Should().Be("{sgt:Plural Text='\\{0} file, or {1}', PluralText=\"\\{0} files}\"}");
        outer.Get("Path").Should().Be("Value");
        MarkupExtensionSyntax.TryParse(outer.Get("Source")!, out var inner, out error).Should().BeTrue(error);
        inner!.Get("Text").Should().Be("{0} file, or {1}");
        inner.Get("PluralText").Should().Be("{0} files}");
    }

    [Test]
    public void TryParse_When_AnUnquotedValueHasAnEscape_Then_TheEscapeIsDroppedAsBefore()
    {
        MarkupExtensionSyntax.TryParse("{sgt:Localize Text=\\{Name\\} here, Context=It's}", out var syntax, out var error).Should().BeTrue(error);

        syntax!.Get("Text").Should().Be("{Name} here");
        syntax.Get("Context").Should().Be("It's");
    }

    [Test]
    public void Run_When_TheSourceIsAConstantText_Then_NoDiagnostic()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <StackPanel>
                <TextBlock Text="{Binding Source={sgt:Localize Text='Open file'}}" />
                <TextBlock Text="{Binding Source={sgt:Localize Text=Save}, Path=Value}" sgt:Localizations.Argument0="{x:Bind ViewModel.UserName}" />
                <TextBlock Text="{Binding Source={sgt:Localize Text='Open', Context=Menu, Domain=Other}}" />
            </StackPanel>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    public void Run_When_TheTextOfASourceIsAMarkupExtension_Then_OnlySGT3009IsReportedForABinding()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <StackPanel>
                <TextBlock Text="{Binding Source={sgt:Localize Text={x:Bind ViewModel.UserName}}}" />
                <TextBlock Text="{Binding Source={sgt:Localize Text={StaticResource Title}}}" />
            </StackPanel>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal(new[] { "SGT3009" }, WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    public void Run_When_APluralSourceIsInASetter_Then_OnlySGT3105IsReported()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <Page.Resources>
                <Style TargetType="TextBlock">
                    <Setter Property="Text" Value="{Binding Source={sgt:Plural Text='One file', PluralText='Many files'}}" />
                </Style>
            </Page.Resources>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal(new[] { "SGT3105" }, WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    public void Run_When_ALibrarysOwnPluralIsTheSourceOfABinding_Then_SGT3016IsReported()
    {
        var project = new WinUITestProject().AsLibrary().AddPage(
            "Panel",
            """<TextBlock Text="{Binding Source={l:Plural Text='One file', PluralText='Many files', NullText='No files'}}" sgt:Localizations.Count="{x:Bind Count}" />""",
            "xmlns:l=\"using:Probe.Library\"");

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal(new[] { "SGT3016" }, WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage().Should().StartWith("{Binding Source={Plural ...}} with 'One file'/'Many files' gets no count:");
    }

    [Test]
    public void Run_When_TheSameTextIsSetOnTheElement_Then_OnlyTheSourceGetsSGT3016AndTheElementKeepsItsEntry()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <StackPanel>
                <TextBlock Text="{sgt:Localize Text='{Done} of {Total} files'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" sgt:Localizations.Argument1="{x:Bind ViewModel.Total}" />
                <TextBlock Text="{Binding Source={sgt:Localize Text='{Done} of {Total} files'}}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" sgt:Localizations.Argument1="{x:Bind ViewModel.Total}" />
            </StackPanel>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal(new[] { "SGT3016" }, WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().Location.GetLineSpan().StartLinePosition.Line.Should().Be(6);
        result.ArgumentNames.Should().Contain("Register(root, null, \"{Done} of {Total} files\", null, null, new string?[] { \"Done\", \"Total\" }, null);");
    }

    [Test]
    public void Run_When_EveryWinUITesterPageIsChecked_Then_SGT3016IsReportedOnlyAtTheP11Sources()
    {
        // The tester suppresses SGT3016 for the whole project, so this guards that no page other than ValuesPage's P11 has such a usage.
        var tester = Path.Combine(FindSourceFolder(), "Sundew.GetText.WinUI.Development.Tester");
        var pages = Directory.GetFiles(tester, "*.xaml", SearchOption.AllDirectories)
            .Where(x => !x.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal) && !x.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .ToList();
        var reported = new List<string>();
        var messages = new List<string>();
        foreach (var page in pages)
        {
            var relative = Path.GetRelativePath(tester, page).Replace('\\', '/');
            var project = new WinUITestProject();
            project.XamlFiles.Add(new XamlFile("C:/Probe/" + relative, File.ReadAllText(page), "ms-appx:///" + relative));
            var result = WinUIGeneratorHarness.Run(project);
            reported.AddRange(result.GeneratorDiagnostics.Where(x => x.Id == "SGT3016").Select(x => relative + ":" + (x.Location.GetLineSpan().StartLinePosition.Line + 1)));
            messages.AddRange(result.GeneratorDiagnostics.Where(x => x.Id == "SGT3016").Select(x => x.GetMessage()));
        }

        var p11 = File.ReadAllLines(Path.Combine(tester, "Pages", "ValuesPage.xaml"))
            .Select((line, index) => (line, index))
            .Where(x => x.line.Contains("{Binding Source={sgt:", StringComparison.Ordinal) || x.line.Contains("<Binding Source=\"{sgt:", StringComparison.Ordinal) || x.line.Contains("<sgt:LocalizeExtension", StringComparison.Ordinal))
            .Select(x => "Pages/ValuesPage.xaml:" + (x.index + 1))
            .ToList();
        pages.Should().HaveCountGreaterThan(5);
        p11.Should().HaveCount(6);
        reported.Should().BeEquivalentTo(p11, string.Join(", ", reported));
        messages.Should().Contain(x => x.Contains("'{0} file'/'{0} files' gets no count:", StringComparison.Ordinal))
            .And.Contain(x => x.Contains("{0} shows empty", StringComparison.Ordinal))
            .And.Contain(x => x.Contains("{Done}, {Total} show as written", StringComparison.Ordinal))
            .And.Contain(x => x.Contains("gets no Value", StringComparison.Ordinal))
            .And.Contain(x => x.Contains("{Binding Source={LocalizeExtension ...}} with 'Signed in as {0}' gets no arguments", StringComparison.Ordinal));
    }

    [Test]
    [Arguments("""<TextBlock sgt:Localizations.Argument0="{x:Bind ViewModel.UserName}"><TextBlock.Text><Binding Source="{sgt:Localize Text='Hi {0}'}" /></TextBlock.Text></TextBlock>""", "{Binding Source={Localize ...}} with 'Hi {0}' gets no arguments", "{0} shows empty;")]
    [Arguments("""<TextBlock sgt:Localizations.Argument0="{x:Bind ViewModel.UserName}"><TextBlock.Text><Binding Mode="OneWay"><Binding.Source><sgt:LocalizeExtension Text="Hi {0}" /></Binding.Source></Binding></TextBlock.Text></TextBlock>""", "{Binding Source={LocalizeExtension ...}} with 'Hi {0}' gets no arguments", "{0} shows empty;")]
    [Arguments("""<TextBlock sgt:Localizations.Value="{x:Bind ViewModel.Status}"><TextBlock.Text><Binding><Binding.Source><sgt:LocalizeExtension /></Binding.Source></Binding></TextBlock.Text></TextBlock>""", "without a Text gets no Value", "and it shows nothing;")]
    [Arguments("""<TextBlock sgt:Localizations.Count="{x:Bind ViewModel.Count}"><TextBlock.Text><Binding Source="{sgt:Plural Text='One file', PluralText='Many files'}" /></TextBlock.Text></TextBlock>""", "{Binding Source={Plural ...}} with 'One file'/'Many files' gets no count:", "its NullText, whatever the count")]
    [Arguments("""<TextBlock sgt:Localizations.Count="{x:Bind ViewModel.Count}"><TextBlock.Text><Binding><Binding.Source><sgt:PluralExtension Text="One file" PluralText="Many files" /></Binding.Source></Binding></TextBlock.Text></TextBlock>""", "{Binding Source={PluralExtension ...}} with 'One file'/'Many files' gets no count:", "its NullText, whatever the count")]
    [Arguments("""<TextBlock sgt:Localizations.Count="{x:Bind ViewModel.Count}"><ToolTipService.ToolTip><Binding Source="{sgt:Plural Text='One file', PluralText='Many files'}" /></ToolTipService.ToolTip></TextBlock>""", "gets no count:", "its NullText, whatever the count")]
    public void Run_When_ATranslationIsTheSourceOfABindingObjectElement_Then_SGT3016AndNoSGT3011(string element, string expectedStart, string expectedConsequence)
    {
        // <Binding Source="{...}"/> and <Binding.Source> reach XamlProvider.ProvideBindingSource as {Binding Source={...}} does (tester P11).
        var project = new WinUITestProject().AddPage("Main", element);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal(new[] { "SGT3016" }, WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage().Should().Contain(expectedStart).And.Contain(expectedConsequence).And.Contain("<TextBlock>");
        result.GeneratorDiagnostics.Single().Location.GetLineSpan().StartLinePosition.Line.Should().Be(4);
        result.Result.Roots.Should().BeEmpty();
    }

    [Test]
    public void Run_When_ABindingObjectElementHasAConstantSource_Then_NoDiagnosticAndTheUsageIsANestedSourceOfTheElement()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <StackPanel>
                <TextBlock><TextBlock.Text><Binding Source="{sgt:Localize Text='Open file'}" /></TextBlock.Text></TextBlock>
                <TextBlock><TextBlock.Text><Binding Path="Value"><Binding.Source><sgt:LocalizeExtension Text="Save" Context="Menu" /></Binding.Source></Binding></TextBlock.Text></TextBlock>
            </StackPanel>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        var scan = XamlFileScanner.Scan(project.XamlFiles[0].Path, project.XamlFiles[0].Text, null, false);
        scan.Elements.SelectMany(x => x.Usages.Select(usage => $"{x.Type.Name} {usage.Kind} {usage.Outer?.Name}.{usage.OuterProperty} {usage.PropertyName} '{usage.Values?.Text}' '{usage.Values?.Context}'"))
            .Should().Equal("TextBlock Nested Binding.Source Text 'Open file' ''", "TextBlock Nested Binding.Source Text 'Save' 'Menu'");
    }

    [Test]
    public void Run_When_ABindingObjectElementWithATranslationSourceIsInASetter_Then_OnlySGT3105IsReported()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <Page.Resources>
                <Style TargetType="TextBlock">
                    <Setter Property="Text">
                        <Setter.Value>
                            <Binding Source="{sgt:Plural Text='One file', PluralText='Many files'}" />
                        </Setter.Value>
                    </Setter>
                </Style>
            </Page.Resources>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal(new[] { "SGT3105" }, WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    [Arguments("{Binding Source={sgt:Localize Text=Rock 'n roll}}", "{sgt:Localize Text=Rock 'n roll}", "Rock 'n roll")]
    [Arguments("{Binding Source={sgt:Localize Text=Don't stop, Context=Song}, Path=Value}", "{sgt:Localize Text=Don't stop, Context=Song}", "Don't stop")]
    [Arguments("{Binding Source={sgt:Localize Text = 'a, {b}'}}", "{sgt:Localize Text = 'a, {b}'}", "a, {b}")]
    public void TryParse_When_ANestedValueHasAnApostropheInAWord_Then_ItIsNotAQuote(string value, string expectedSource, string expectedText)
    {
        MarkupExtensionSyntax.TryParse(value, out var outer, out var error).Should().BeTrue(error);

        outer!.Get("Source").Should().Be(expectedSource);
        MarkupExtensionSyntax.TryParse(outer.Get("Source")!, out var inner, out error).Should().BeTrue(error);
        inner!.Get("Text").Should().Be(expectedText);
    }

    [Test]
    public void TryParse_When_ANestedExtensionHasAQuotedPositionalValue_Then_ItIsCopiedAsWritten()
    {
        MarkupExtensionSyntax.TryParse("{Binding Source={x:Foo 'a, {b}'}, Path=Value}", out var outer, out var error).Should().BeTrue(error);

        outer!.Get("Source").Should().Be("{x:Foo 'a, {b}'}");
        outer.Get("Path").Should().Be("Value");
    }

    private static string FindSourceFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Sundew.GetText.slnx")))
        {
            directory = directory.Parent;
        }

        directory.Should().NotBeNull("the tests run from the repository's Source folder");
        return directory!.FullName;
    }
}
