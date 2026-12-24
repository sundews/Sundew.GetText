// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NamesTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Generator.Tests;

using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.Wpf.Generator.Tests.Infrastructure;
using Sundew.GetText.Xaml.Generator;
using Sundew.GetText.Xaml.Generator.Model;
using TUnit.Core;

/// <summary>
/// What the XAML scan reads from a usage: its texts, the name of each argument and its count, as the run time reads them.
/// </summary>
public class NamesTest
{
    [Test]
    [Arguments("{Binding Done}", "Done")]
    [Arguments("{Binding Path=Sub.Total}", "Total")]
    [Arguments("{Binding Path=(Grid.Row).Total}", "Total")]
    [Arguments("{Binding ElementName=Box, Path=Text}", "Text")]
    [Arguments("{TemplateBinding Tag}", "Tag")]
    [Arguments("{sgt:Arg Who, {Binding}}", "Who")]
    [Arguments("{sgt:Arg Placeholder=Who, Value=Carol}", "Who")]
    [Arguments("{sgt:ArgExtension Who, {Binding}}", "Who")]
    [Arguments("{sgt:Arg Value={Binding Who}}", null)]
    [Arguments("{sgt:Arg Name=Who, Value={Binding Who}}", null)]
    [Arguments("{Binding}", null)]
    [Arguments("{Binding Items[0]}", null)]
    [Arguments("{Binding !IsOn}", null)]
    [Arguments("{Binding (Grid.Row)}", null)]
    [Arguments("{Binding ElementName=Box}", null)]
    [Arguments("{x:Static SystemParameters.CaptionHeight}", null)]
    [Arguments("{StaticResource Key}", null)]
    [Arguments("Carol", null)]
    public void Scan_When_AnArgumentIsGiven_Then_ItsNameIsTheOneTheRunTimeReads(string argument, string? name)
    {
        var usage = ScanSingle("""<TextBlock Text="{sgt:Localize '{}{0}', """ + argument + """}" />""");

        usage.Arguments.Single().Value.Name.Should().Be(name);
    }

    [Test]
    public void Scan_When_ArgumentsAreGivenInEveryForm_Then_TheyShareOneIndexSpace()
    {
        var body = """
            <TextBlock>
              <TextBlock.Text>
                <sgt:Localize Text="{}{A} {B} {C} {D}" Argument3="{Binding D}">
                  <Binding Path="A" />
                  <sgt:Arg Placeholder="B" Value="{Binding Other}" />
                  <Binding Path="Sub.C" />
                </sgt:Localize>
              </TextBlock.Text>
            </TextBlock>
            """;

        var usage = ScanSingle(body);

        usage.Text.Should().Be("{A} {B} {C} {D}");
        usage.Arguments.Select(x => (x.Index, x.Source, x.Value.Name)).Should().BeEquivalentTo(new[]
        {
            (3, XamlArgumentSource.Property, "D"),
            (0, XamlArgumentSource.Content, "A"),
            (1, XamlArgumentSource.Content, "B"),
            (2, XamlArgumentSource.Content, "C"),
        });
    }

    [Test]
    public void Scan_When_ContentFollowsPositionalArguments_Then_ItsIndexesFollowThem()
    {
        var usage = ScanSingle("""<TextBlock><TextBlock.Text><sgt:Localize Text="{}{0}{1}"><Binding Path="A" /></sgt:Localize></TextBlock.Text></TextBlock>""");

        usage.Arguments.Single().Index.Should().Be(0);
        ScanSingle("""<TextBlock Text="{sgt:Plural '{}{0}', '{}{0}{1}{2}', {Binding A}, {Binding B}, Argument2={Binding C}}" />""").Arguments.Select(x => x.Index).Should().Equal(0, 1, 2);
    }

    [Test]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Done} files'}" />""", "{Done} files")]
    [Arguments("""<TextBlock Text="{sgt:Localize '\{0} files'}" />""", "{0} files")]
    [Arguments("""<TextBlock Text="{sgt:Localize Text='{}{0} files'}" />""", "{0} files")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize Text="{}{0} files" /></TextBlock.Text></TextBlock>""", "{0} files")]
    [Arguments("""<TextBlock Text="{sgt:Localize 'It\'s, here'}" />""", "It's, here")]
    [Arguments("""<TextBlock Text="{sgt:Localize Open\, file}" />""", "Open, file")]
    public void Scan_When_TheTextIsEscaped_Then_TheTextIsTheOneWpfGives(string body, string text)
    {
        ScanSingle(body).Text.Should().Be(text);
    }

    [Test]
    public void Scan_When_APluralIsCounted_Then_TheCountIsRead()
    {
        ScanSingle("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}}" />""").Count!.Name.Should().Be("FileCount");
        ScanSingle("""<TextBlock Text="{sgt:Plural '{}{Total} file', '{}{Total} files', {Binding Total}, Count=Total}" />""").Count!.Raw.Should().Be("Total");
        ScanSingle("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files'}" />""").Count.Should().BeNull();
    }

    [Test]
    public void Scan_When_ALocalizeIsInASetterOrABindingSource_Then_ItsContextIsKnown()
    {
        ScanSingle("""<Style TargetType="TextBlock"><Setter Property="ToolTip" Value="{sgt:Localize Open}" /></Style>""").Context.Should().Be(XamlUsageContext.SetterValue);
        ScanSingle("""<TextBlock Text="{Binding Source={sgt:Localize Open}}" />""").Context.Should().Be(XamlUsageContext.BindingSource);
        ScanSingle("""<TextBlock Text="{Binding Path=Text, Source={sgt:Localize Open}}" />""").Context.Should().Be(XamlUsageContext.BindingSource);
    }

    [Test]
    public void Scan_When_ExtensionsAreNested_Then_EachIsAUsage()
    {
        var model = Scan("""<TextBlock Text="{sgt:Localize '{}{0}: {1}', {sgt:Localize Name}, {sgt:Plural One, Many, Count=2}}" />""");

        model.Usages.Select(x => (x.Text, x.Context)).Should().Equal(("{0}: {1}", XamlUsageContext.Property), ("Name", XamlUsageContext.Nested), ("One", XamlUsageContext.Nested));
    }

    [Test]
    public void Scan_When_AnElementUsageHasAnExtensionInAnAttribute_Then_ItIsAUsageToo()
    {
        var model = Scan("""<TextBlock><TextBlock.Text><sgt:Localize Text="{}{0} files" Value="{sgt:Localize Many}" /></TextBlock.Text></TextBlock>""");

        model.Usages.Select(x => (x.Text, x.Context)).Should().Equal(("{0} files", XamlUsageContext.Property), ("Many", XamlUsageContext.Nested));
    }

    [Test]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Plural Text=\{0\} file, PluralText=\{0\} files, Count={Binding FileCount}}}" />""", "{0} file", "{0} files")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize Text=Don\'t stop}, Path=Text}" />""", "Don't stop", null)]
    public void Scan_When_ATranslationSourceHasEscapesOrQuotedBracesInItsValues_Then_ItsTextIsRead(string body, string expectedText, string? expectedPluralText)
    {
        // As WPF's markup compiler and System.Xaml read it (a quoted value with braces or escapes in a nested extension is MC3043 there).
        var usage = ScanSingle(body);

        usage.Context.Should().Be(XamlUsageContext.BindingSource);
        usage.Text.Should().Be(expectedText);
        usage.PluralText.Should().Be(expectedPluralText);
    }

    private static XamlUsage ScanSingle(string body)
    {
        var model = Scan(body);
        model.Error.Should().BeNull();
        return model.Usages.Single();
    }

    private static XamlFileModel Scan(string body)
    {
        var result = WpfGeneratorHarness.Run(new WpfTestProject().AddControl("Main", body));
        return (XamlFileModel)result.Run.TrackedSteps[XamlGeneratorPipeline.XamlFileStep].Single().Outputs.Single().Value;
    }
}
