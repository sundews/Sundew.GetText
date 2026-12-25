// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ArgumentNamesTest.cs" company="Sundews">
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
/// The argument names of each XAML file: derived from binding paths, checked, and registered per file.
/// </summary>
public class ArgumentNamesTest
{
    [Test]
    [Arguments("{x:Bind ViewModel.Done, Mode=OneWay}", "Done")]
    [Arguments("{x:Bind Done}", "Done")]
    [Arguments("{x:Bind ((local:Model)ViewModel.Item).Done, Mode=OneWay}", "Done")]
    [Arguments("{x:Bind ViewModel.Items[0].Done}", "Done")]
    [Arguments("{Binding Done}", "Done")]
    [Arguments("{Binding Path=Progress.Done, Mode=OneWay}", "Done")]
    [Arguments("{Binding Text, ElementName=box}", "Text")]
    [Arguments("{TemplateBinding Done}", "Done")]
    [Arguments("{TemplateBinding Property=Done}", "Done")]
    public void Run_When_AnArgumentIsBound_Then_ItIsNamedAfterTheLastSegmentOfThePath(string binding, string expectedName)
    {
        var project = new WinUITestProject().AddPage("Main", $$"""<TextBlock Text="{sgt:Localize Text='{{{expectedName}}} items'}" sgt:Localizations.Argument0="{{binding}}" />""", "xmlns:local=\"using:Probe\"");

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.CompileDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.CompileDiagnostics));
        var entry = result.Result.Roots.Single().Entries.Single();
        entry.Names.Should().Equal(expectedName);
        result.ArgumentNames.Should().Contain("global::Sundew.GetText.Xaml.ArgumentNames.Root(\"Probe\", \"ms-appx:///Views/Main.xaml\", null, \"Probe.Views.Main\", false, null, \"Views/Main.xaml\");");
        result.ArgumentNames.Should().Contain("global::Sundew.GetText.Xaml.ArgumentNames.Register(root, null, \"{" + expectedName + "} items\", null, null, new string?[] { \"" + expectedName + "\" }, null);");
    }

    [Test]
    [Arguments("{x:Bind ViewModel.Items[0]}", "ends in an indexer")]
    [Arguments("{Binding}", "has no path")]
    [Arguments("{Binding ElementName=box}", "has no path")]
    [Arguments("{TemplateBinding}", "has no path")]
    [Arguments("{StaticResource Done}", "is not {x:Bind}, {Binding} or {TemplateBinding}")]
    [Arguments("{x:Bind ViewModel.Format(ViewModel.Done)}", "ends in a function call")]
    [Arguments("{x:Bind !ViewModel.IsDone}", "is a negation")]
    [Arguments("12", "a literal value has no name")]
    public void Run_When_NoNameCanBeDerived_Then_SGT3006WarnsWithTheReason(string binding, string reason)
    {
        var project = new WinUITestProject().AddPage("Main", $$"""<TextBlock Text="{sgt:Localize Text='{Done} items'}" sgt:Localizations.Argument0="{{binding}}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3006");
        var diagnostic = result.GeneratorDiagnostics.Single();
        diagnostic.Severity.Should().Be(Microsoft.CodeAnalysis.DiagnosticSeverity.Warning);
        diagnostic.GetMessage().Should().Contain(reason).And.EndWith("; it fills only the hole {0}, and a named hole without its argument stays visible, so name it with <sgt:Arg Placeholder=\"...\" Value=\"...\"/>");
    }

    [Test]
    public void Run_When_ANumberedHoleIsNotAtItsNumber_Then_SGT3024SaysThatTheTextIsShownAsWritten()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{Title} by {0}'}" sgt:Localizations.Argument0="Carol" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3024");
        result.GeneratorDiagnostics.Single().GetMessage().Should().Be("'{Title} by {0}' is shown as written, with its holes unfilled: {0} is hole 1 of the text, counted from 0; name it, or give it that number for an argument without a name");
    }

    [Test]
    public void Run_When_AMisplacedNumberHasASpace_Then_SGT3024NamesIt()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{Title} by {0 }'}" sgt:Localizations.Argument0="Carol" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3024");
        result.GeneratorDiagnostics.Single().GetMessage().Should().Contain(": {0 } is hole 1 of the text");
    }

    [Test]
    [Arguments("{0} by {Author}", """sgt:Localizations.Argument0="{x:Bind ViewModel.Title}" sgt:Localizations.Argument1="{x:Bind ViewModel.Author}" """, "")]
    [Arguments("{0} by {Author}", """sgt:Localizations.Value="{x:Bind ViewModel.Title}" sgt:Localizations.Argument1="{x:Bind ViewModel.Author}" """, "")]
    [Arguments("{Author} wrote {1}", """sgt:Localizations.Argument0="{x:Bind ViewModel.Author}" sgt:Localizations.Argument1="{x:Bind ViewModel.Title}" """, "")]
    [Arguments("{0} by {Author}", "", """<sgt:Arg Placeholder="0" Value="{x:Bind ViewModel.Title}" /><sgt:Arg Placeholder="Author" Value="Carol" />""")]
    [Arguments("{0} by {Author}", """sgt:Localizations.Argument0="{x:Bind ViewModel.Title}" """, """<sgt:Arg Placeholder=" Author " Value="Carol" />""")]
    [Arguments("{0} by {1}", "", "")]
    public void Run_When_ATextMixesNamedAndNumberedHoles_Then_TheArgumentWithTheNumberFillsIt(string text, string attributes, string arguments)
    {
        var project = new WinUITestProject().AddPage("Main", CreateBlock("Localize Text='" + text + "'", attributes, arguments));

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.CompileDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.CompileDiagnostics));
    }

    [Test]
    [Arguments("Localize Text='{Title} by {1}'", """sgt:Localizations.Argument0="{x:Bind ViewModel.Title}" """, "{1} in '{Title} by {1}' has no argument, so it shows nothing; set sgt:Localizations.ArgumentN with its number, or name it")]
    [Arguments("Localize Text='{0} by {1}'", """sgt:Localizations.Argument0="{x:Bind ViewModel.Title}" """, "{1} in '{0} by {1}' has no argument, so it shows nothing; set sgt:Localizations.ArgumentN with its number, or name it")]
    [Arguments("Localize Text='{0} by {Author}'", """sgt:Localizations.Argument0="{x:Bind ViewModel.Author}" """, "{0} in '{0} by {Author}' shows Localizations.Argument0=\"{x:Bind ViewModel.Author}\", which {Author} shows too; set sgt:Localizations.ArgumentN with its number, or name it")]
    [Arguments("Plural Text='{0} of {1} file', PluralText='{0} of {1} files'", """sgt:Localizations.Count="{x:Bind ViewModel.Total}" """, "{1} in '{0} of {1} file'/'{0} of {1} files' has no argument, so the text is shown as written; the count is {0} only in a plural without arguments and names, so write {Total} for it, and name the other holes")]
    [Arguments("Plural Text='{0} file in {Folder}', PluralText='{0} files in {Folder}'", """sgt:Localizations.Argument0="{x:Bind ViewModel.Folder}" sgt:Localizations.Count="{x:Bind ViewModel.Items[0]}" """, "which {Folder} shows too; the count is {0} only in a plural without arguments and names, so write {Count} for it, with <sgt:Arg Placeholder=\"Count\" Value=\"...\"/>, and name the other holes")]
    public void Run_When_ANumberedHoleHasNoArgumentOfItsOwn_Then_SGT3025SaysWhatItShows(string usage, string attributes, string message)
    {
        var result = WinUIGeneratorHarness.Run(new WinUITestProject().AddPage("Main", CreateBlock(usage, attributes, string.Empty)));

        result.Ids.Should().Equal("SGT3025");
        result.GeneratorDiagnostics.Single().Severity.Should().Be(Microsoft.CodeAnalysis.DiagnosticSeverity.Warning);
        result.GeneratorDiagnostics.Single().GetMessage().Should().Contain(message);
    }

    [Test]
    public void Run_When_AnArgumentIsWrittenAsAPropertyElement_Then_ItFillsTheHoleWithItsNumber()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <TextBlock Text="{sgt:Localize Text='{0} by {1}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Title}">
                <sgt:Localizations.Argument1>Carol</sgt:Localizations.Argument1>
            </TextBlock>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    [Arguments("""<sgt:Arg Placeholder="{x:Bind ViewModel.Name}" Value="Carol" />""")]
    [Arguments("""<sgt:Arg Value="Carol"><sgt:Arg.Placeholder><StaticResource ResourceKey="Name" /></sgt:Arg.Placeholder></sgt:Arg>""")]
    public void Run_When_ThePlaceholderIsNotAText_Then_SGT3006SaysThatTheBuildCannotCheckIt(string argument)
    {
        var project = new WinUITestProject().AddPage("Main", CreateBlock("Localize Text='{Done} files'", string.Empty, argument));

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3006");
        result.GeneratorDiagnostics.Single().GetMessage().Should().Be("No name for <Arg> in '{Done} files': its Placeholder is not a text; the build cannot check which hole it fills; write the name as a text, as in <sgt:Arg Placeholder=\"...\" Value=\"...\"/>");
    }

    [Test]
    public void Run_When_TheUnnamedArgumentFillsANumberedHole_Then_TheNamedHoleIsReportedToo()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{0} by {Author}'}" sgt:Localizations.Argument0="Carol" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().BeEquivalentTo("SGT3006", "SGT3002");
        result.GeneratorDiagnostics.Single(x => x.Id == "SGT3002").GetMessage().Should().StartWith("{Author} in ");
    }

    [Test]
    public void Run_When_TheElementFormNamesTheArguments_Then_NoDiagnosticAndNoEntryIsNeeded()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <TextBlock Text="{sgt:Localize Text='{Done} of {Total} files'}">
                <sgt:Localizations.Arguments>
                    <sgt:Arg Placeholder="Done" Value="{x:Bind ViewModel.Done, Mode=OneWay}" />
                    <sgt:Arg Placeholder="Total" Value="{x:Bind ViewModel.Count, Mode=OneWay}" />
                </sgt:Localizations.Arguments>
            </TextBlock>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.Result.Roots.Should().BeEmpty();
    }

    [Test]
    public void Run_When_AnElementFormArgumentHasNoPlaceholder_Then_SGT3006SaysThatItFillsNoHole()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <TextBlock Text="{sgt:Localize Text='{Done} files'}">
                <sgt:Localizations.Arguments>
                    <sgt:Arg Value="{x:Bind ViewModel.Done, Mode=OneWay}" />
                </sgt:Localizations.Arguments>
            </TextBlock>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().BeEquivalentTo("SGT3006", "SGT3002");
        result.GeneratorDiagnostics.Single(x => x.Id == "SGT3006").GetMessage().Should().Be("No name for <Arg> in '{Done} files': it has no Placeholder; it fills no hole, so name it with <sgt:Arg Placeholder=\"...\" Value=\"...\"/>");
    }

    [Test]
    public void Run_When_ANameOfTheTextHasNoArgument_Then_SGT3002IsReported()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{Done} of {Total} files'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3002");
        result.GeneratorDiagnostics.Single().GetMessage().Should().StartWith("{Total} in '{Done} of {Total} files' has no argument on <TextBlock>");
        result.Result.Roots.Should().BeEmpty();
    }

    [Test]
    public void Run_When_AnArgumentNameIsInNoTextOfTheElement_Then_SGT3003IsReportedButANameOfTheOtherTextIsAccepted()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <TextBlock Text="{sgt:Localize Text='{Done} files'}"
                       ToolTipService.ToolTip="{sgt:Localize Text='{Total} in all'}"
                       sgt:Localizations.Argument0="{x:Bind ViewModel.Done}"
                       sgt:Localizations.Argument1="{x:Bind ViewModel.Total}"
                       sgt:Localizations.Argument2="{x:Bind ViewModel.Typo}" />
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3003");
        result.GeneratorDiagnostics.Single().GetMessage().Should().Contain("is named 'Typo'").And.Contain("{Done}, {Total}");
    }

    [Test]
    public void Run_When_TwoArgumentsDeriveOrHaveTheSameName_Then_SGT3004AndSGT3005AreReported()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <StackPanel>
                <TextBlock Text="{sgt:Localize Text='{Name} to {Name}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Source.Name}" sgt:Localizations.Argument1="{x:Bind ViewModel.Target.Name}" />
                <TextBlock Text="{sgt:Localize Text='{Name}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Name}">
                    <sgt:Localizations.Arguments>
                        <sgt:Arg Placeholder="Name" Value="{x:Bind ViewModel.Other}" />
                    </sgt:Localizations.Arguments>
                </TextBlock>
            </StackPanel>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().BeEquivalentTo("SGT3004", "SGT3005");
    }

    [Test]
    public void Run_When_OneFileUsesATextWithDifferentNames_Then_EntriesAreSplitByXNameOrSGT3007IsReported()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <StackPanel>
                <TextBlock x:Name="first" Text="{sgt:Localize Text='{Done} of {Total}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" sgt:Localizations.Argument1="{x:Bind ViewModel.Total}" />
                <TextBlock x:Name="second" Text="{sgt:Localize Text='{Done} of {Total}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Total}" sgt:Localizations.Argument1="{x:Bind ViewModel.Done}" />
            </StackPanel>
            """).AddPage("Other", """
            <StackPanel>
                <TextBlock Text="{sgt:Localize Text='{Done} of {Total}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" sgt:Localizations.Argument1="{x:Bind ViewModel.Total}" />
                <TextBlock Text="{sgt:Localize Text='{Done} of {Total}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Total}" sgt:Localizations.Argument1="{x:Bind ViewModel.Done}" />
            </StackPanel>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3007", "SGT3007");
        result.GeneratorDiagnostics.Should().OnlyContain(x => x.Location.GetLineSpan().Path == "C:/Probe/Views/Other.xaml");
        var main = result.Result.Roots.Single();
        main.Uri.Should().Be("ms-appx:///Views/Main.xaml");
        main.Entries.Select(x => x.ElementName + ":" + string.Join(",", x.Names)).Should().BeEquivalentTo("first:Done,Total", "second:Total,Done");
    }

    [Test]
    public void Run_When_TwoFilesUseATextWithDifferentNames_Then_EachFileGetsItsOwnRootAndNoDiagnostic()
    {
        var project = new WinUITestProject()
            .AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{Done} of {Total}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" sgt:Localizations.Argument1="{x:Bind ViewModel.Total}" />""")
            .AddPage("Other", """<TextBlock Text="{sgt:Localize Text='{Done} of {Total}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Total}" sgt:Localizations.Argument1="{x:Bind ViewModel.Done}" />""");

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.CompileDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.CompileDiagnostics));
        result.Result.Roots.Select(x => x.Uri + ":" + string.Join(",", x.Entries.Single().Names)).Should().BeEquivalentTo("ms-appx:///Views/Main.xaml:Done,Total", "ms-appx:///Views/Other.xaml:Total,Done");
    }

    [Test]
    public void Run_When_TheExtensionCannotBeParsedOrHasABinding_Then_SGT3008AndSGT3009AreReported()
    {
        var project = new WinUITestProject().AddPage("Main", """
            <StackPanel>
                <TextBlock Text="{sgt:Localize Text='Open}" />
                <TextBlock Text="{sgt:Localize Text={x:Bind ViewModel.Title}}" />
            </StackPanel>
            """);

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().BeEquivalentTo("SGT3008", "SGT3009");
        result.GeneratorDiagnostics.Single(x => x.Id == "SGT3009").GetMessage().Should().StartWith("{x:Bind} on {Localize}.Text compiles but fails at startup");
    }

    [Test]
    [Arguments("""{sgt:Localize Text={x:Bind ViewModel.Caption}}""", "SGT3009", "{x:Bind} on {Localize}.Text compiles but fails at startup: Text is the source text and cannot be bound; bind sgt:Localizations.Value on the element instead")]
    [Arguments("""{sgt:Localize Text={Binding Caption}}""", "SGT3009", "{Binding} on {Localize}.Text compiles but fails at startup: Text is the source text and cannot be bound; bind sgt:Localizations.Value on the element instead")]
    [Arguments("""{sgt:Localize {Binding Caption}}""", "SGT3009", "{Binding} on {Localize} does not work: the text is the source text and cannot be bound; bind sgt:Localizations.Value on the element instead")]
    [Arguments("""{sgt:Plural Text={x:Bind ViewModel.Files}, PluralText='Many files', Count=2}""", "SGT3009", "{x:Bind} on {Plural}.Text compiles but fails at startup: Text is the source text and cannot be bound; for a finished plural from C#, use {x:Bind ViewModel.Files.Text, Mode=OneWay} instead of {Plural}")]
    [Arguments("""{sgt:Plural {Binding One}, {Binding Many}}""", "SGT3009", "{Binding} on {Plural} does not work: the text is the source text and cannot be bound; for a finished plural from C#, use {x:Bind ViewModel.Files.Text, Mode=OneWay} instead of {Plural}")]
    [Arguments("""{sgt:Localize Text=Open, Context={x:Bind ViewModel.Kind}}""", "SGT3009", "{x:Bind} on {Localize}.Context compiles but fails at startup: Context takes a written text and cannot be bound")]
    [Arguments("""{sgt:Localize Text=Open, Domain={Binding Kind}}""", "SGT3009", "{Binding} on {Localize}.Domain compiles but fails at startup: Domain takes a written text and cannot be bound")]
    [Arguments("""{sgt:Plural Text='One file', PluralText='Many files', Count={x:Bind ViewModel.Done}}""", "SGT3011,SGT3009", "{x:Bind} on {Plural}.Count compiles but fails at startup; bind sgt:Localizations.Count on the element instead")]
    [Arguments("""{sgt:Localize Text='Status: {0}', Value={x:Bind ViewModel.Done}}""", "SGT3009", "{x:Bind} on {Localize}.Value compiles but fails at startup; put bound values on sgt:Localizations.Value or ArgumentN")]
    [Arguments("""{sgt:Plural Value={x:Bind ViewModel.Files}}""", "SGT3008", "{Plural} on 'Text' could not be read: a plural has no Value; set sgt:Localizations.Count on the element for the number, or, for a finished plural from C#, use {x:Bind ViewModel.Files.Text, Mode=OneWay} instead of {Plural}")]
    [Arguments("""{sgt:Plural Text='One file', PluralText='Many files', Value=3}""", "SGT3008", "{Plural} on 'Text' could not be read: a plural has no Value; set sgt:Localizations.Count on the element for the number, or, for a finished plural from C#, use {x:Bind ViewModel.Files.Text, Mode=OneWay} instead of {Plural}")]
    public void Run_When_AValueIsWrittenWhereATextOrCountBelongs_Then_TheMessageSaysWhatToWrite(string usage, string id, string message)
    {
        var result = WinUIGeneratorHarness.Run(new WinUITestProject().AddPage("Main", "<TextBlock Text=\"" + usage + "\" />"));

        result.Ids.Should().BeEquivalentTo(id.Split(','), WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single(x => x.Id == id.Split(',').Last()).GetMessage().Should().Be(message);
    }

    [Test]
    public void Run_When_AnExtensionIsTheContentOfAnElement_Then_SGT3008NamesNoProperty()
    {
        var result = WinUIGeneratorHarness.Run(new WinUITestProject().AddPage("Main", """<Button><sgt:PluralExtension Text="One file" PluralText="Many files" Value="3" /></Button>"""));

        result.GeneratorDiagnostics.Single(x => x.Id == "SGT3008").GetMessage().Should().StartWith("{PluralExtension} could not be read: a plural has no Value;");
    }

    [Test]
    public void Run_When_AnElementGivesAPluralTextABinding_Then_SGT3009SaysWhatToWrite()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock><TextBlock.Text><sgt:PluralExtension Text="One file" PluralText="{Binding Files}" Count="Total" /></TextBlock.Text></TextBlock>""");

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.First(x => x.Id == "SGT3009").GetMessage().Should().Be("{Binding} on {PluralExtension}.PluralText compiles but fails at startup: PluralText is the source text and cannot be bound; for a finished plural from C#, use {x:Bind ViewModel.Files.Text, Mode=OneWay} instead of {Plural}");
    }

    [Test]
    public void Run_When_TwoFilesHaveTheSameUri_Then_SGT3012Warns()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text='Open'}" />""");
        project.XamlFiles.Add(project.XamlFiles[0] with { Path = "C:/Probe/Copy/Main.xaml" });

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3012");
        result.GeneratorDiagnostics.Single().Severity.Should().Be(Microsoft.CodeAnalysis.DiagnosticSeverity.Warning);
    }

    [Test]
    public void Run_When_AFileIsInAdditionalFilesTwice_Then_ItIsReadOnce()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{Done}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" />""");
        project.XamlFiles.Add(project.XamlFiles[0] with { Path = "C:/Probe/Views/../Views/Main.xaml" });

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.Result.Files.Should().Be(1);
    }

    [Test]
    public void Run_When_ALibraryThemeDictionaryHasNames_Then_ItsFingerprintAndAlternateUriAreEmitted()
    {
        var project = new WinUITestProject("""
            namespace Probe.Library.Controls;

            public partial class Card : Microsoft.UI.Xaml.Controls.Control
            {
            }
            """).AsLibrary();
        const string Xaml = """
            <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                                xmlns:l="using:Probe.Library"
                                xmlns:sgt="using:Sundew.GetText"
                                xmlns:controls="using:Probe.Library.Controls">
                <x:String x:Key="Greeting">Hi</x:String>
                <Style TargetType="controls:Card">
                    <Setter Property="Template">
                        <Setter.Value>
                            <ControlTemplate TargetType="controls:Card">
                                <TextBlock Text="{l:Localize Text='{Done} done'}" sgt:Localizations.Argument0="{Binding Done}" />
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>
            </ResourceDictionary>
            """;
        project.XamlFiles.Add(new XamlFile("C:/Probe/Themes/Generic.xaml", Xaml, "ms-appx:///Probe.Library/Themes/Generic.xaml"));

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.CompileDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.CompileDiagnostics));
        result.ArgumentNames.Should().Contain("ArgumentNames.Root(\"Probe.Library\", \"ms-appx:///Probe.Library/Themes/Generic.xaml\", new string[] { \"ms-resource:///Files/probe.library/themes/generic.xaml\" }, null, false, new object[] { \"Greeting\", typeof(global::Probe.Library.Controls.Card) }, \"Themes/Generic.xaml\");");
    }

    [Test]
    public void Run_When_ADictionaryHasAnEntryWithoutALiteralKey_Then_NoFingerprintIsEmitted()
    {
        var project = new WinUITestProject();
        const string Xaml = """
            <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                                xmlns:sgt="using:Sundew.GetText">
                <x:String x:Key="{StaticResource Other}">Hi</x:String>
                <DataTemplate x:Key="Row">
                    <TextBlock Text="{sgt:Localize Text='{Done} done'}" sgt:Localizations.Argument0="{Binding Done}" />
                </DataTemplate>
            </ResourceDictionary>
            """;
        project.XamlFiles.Add(new XamlFile("C:/Probe/Themes/Generic.xaml", Xaml, "ms-appx:///Themes/Generic.xaml"));

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.ArgumentNames.Should().Contain("ArgumentNames.Root(\"Probe\", \"ms-appx:///Themes/Generic.xaml\", new string[] { \"ms-resource:///Files/themes/generic.xaml\" }, null, false, null, \"Themes/Generic.xaml\");");
    }

    [Test]
    public void Run_When_TheFileIsAppXaml_Then_ItsRootIsFlaggedAsTheApplication()
    {
        var project = new WinUITestProject();
        const string Xaml = """
            <Application x:Class="Probe.App"
                         xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                         xmlns:sgt="using:Sundew.GetText">
                <Application.Resources>
                    <DataTemplate x:Key="Row">
                        <TextBlock Text="{sgt:Localize Text='{Done} done'}" sgt:Localizations.Argument0="{Binding Done}" />
                    </DataTemplate>
                </Application.Resources>
            </Application>
            """;
        project.XamlFiles.Add(new XamlFile("C:/Probe/App.xaml", Xaml, "ms-appx:///App.xaml", true));

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.ArgumentNames.Should().Contain("ArgumentNames.Root(\"Probe\", \"ms-appx:///App.xaml\", null, \"Probe.App\", true, null, \"App.xaml\");");
    }

    [Test]
    public void Run_When_AFileHasNoUri_Then_ItIsIdentifiedByItsClass()
    {
        var project = new WinUITestProject().AddPage("Main", """<TextBlock Text="{sgt:Localize Text='{Done}'}" sgt:Localizations.Argument0="{x:Bind ViewModel.Done}" />""");
        project.XamlFiles[0] = project.XamlFiles[0] with { Uri = null };

        var result = WinUIGeneratorHarness.Run(project);

        result.ArgumentNames.Should().Contain("ArgumentNames.Root(\"Probe\", null, null, \"Probe.Views.Main\", false, null, \"Views/Main.xaml\");");
    }

    [Test]
    public void Run_When_FilesHaveNeitherUriNorClass_Then_EachRootHasItsPathInTheProject()
    {
        const string Dictionary = """
            <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:sgt="using:Sundew.GetText">
                <DataTemplate x:Key="KEY">
                    <TextBlock Text="{sgt:Localize Text='{Done} of {Total}'}" sgt:Localizations.Argument0="{TemplateBinding ORDER0}" sgt:Localizations.Argument1="{TemplateBinding ORDER1}" />
                </DataTemplate>
            </ResourceDictionary>
            """;
        var project = new WinUITestProject();
        project.XamlFiles.Add(new XamlFile("C:/Probe/Themes/Light.xaml", Dictionary.Replace("KEY", "Light").Replace("ORDER0", "Done").Replace("ORDER1", "Total"), null));
        project.XamlFiles.Add(new XamlFile("C:/Probe/Themes/Dark.xaml", Dictionary.Replace("KEY", "Dark").Replace("ORDER0", "Total").Replace("ORDER1", "Done"), null));

        var result = WinUIGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(WinUIHarnessResult.Describe(result.GeneratorDiagnostics));
        result.Result.Roots.Select(x => x.File).Should().BeEquivalentTo("Themes/Light.xaml", "Themes/Dark.xaml");
    }

    [Test]
    public void Run_When_AXamlFileIsNotXml_Then_SGT3001WarnsAtTheError()
    {
        var project = new WinUITestProject();
        project.XamlFiles.Add(new XamlFile("C:/Probe/Broken.xaml", "<Page>\n  <TextBlock>\n</Page>", "ms-appx:///Broken.xaml"));

        var result = WinUIGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3001");
        result.GeneratorDiagnostics.Single().Location.GetLineSpan().StartLinePosition.Line.Should().Be(2);
    }

    private static string CreateBlock(string usage, string attributes, string arguments)
    {
        var elements = arguments.Length == 0 ? string.Empty : "<sgt:Localizations.Arguments>" + arguments + "</sgt:Localizations.Arguments>";
        return "<TextBlock Text=\"{sgt:" + usage + "}\" " + attributes + ">" + elements + "</TextBlock>";
    }
}
