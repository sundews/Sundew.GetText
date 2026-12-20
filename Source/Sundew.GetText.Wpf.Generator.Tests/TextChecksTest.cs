// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TextChecksTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Generator.Tests;

using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.Wpf.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Every diagnostic of the WPF generator, positive and negative, with its file, line and column.
/// </summary>
public class TextChecksTest
{
    private const string File = "C:/Probe/Views/Main.xaml";

    [Test]
    public void Run_When_TheXamlIsNotXml_Then_SGT3001WarnsAtTheError()
    {
        var project = new WpfTestProject();
        project.XamlFiles.Add(new XamlFile(File, "<UserControl>\n  <TextBlock>\n</UserControl>"));

        var result = WpfGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3001");
        ExtensionsTest.Position(result.GeneratorDiagnostics.Single()).Should().Be((File, 3, 3));
    }

    [Test]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Done} of {Total}', {Binding Done}}" />""", "SGT3002", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Done} files', {Binding Done}, {Binding Total}}" />""", "SGT3003", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Done}', {Binding A.Done}, {Binding B.Done}}" />""", "SGT3004", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who}', {sgt:Arg Who, {Binding A}}, {sgt:Arg Who, {Binding B}}}" />""", "SGT3005", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who} signed in', {Binding}}" />""", "SGT3006", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who} signed in', {Binding Items[0]}}" />""", "SGT3006", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who} signed in', {Binding !IsOn}}" />""", "SGT3006", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who} signed in', Carol}" />""", "SGT3006", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who} signed in', {Binding ElementName=Box}}" />""", "SGT3006", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who} signed in', {sgt:Localize Carol}}" />""", "SGT3006", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize 'Open'" />""", "SGT3008", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Open, Nope=1}" />""", "SGT3008", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Open, Argument10=1}" />""", "SGT3008", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Plural '{0} file', '{0} files', Count=2}" />""", "SGT3008", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0} {1}', {Binding A}, Argument0={Binding B}}" />""", "SGT3008", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{Done} of {Total} file', '{}{Done} of {Total} files', {Binding Done}, {Binding Total}}" />""", "SGT3011", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{Done} file', '{}{Done} files', {Binding Done}, Count=Nope}" />""", "SGT3011", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Plural 'One file', 'Many files'}" />""", "SGT3011", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Total:N2} or {Total:N0}', {Binding Total}}" />""", "SGT3014", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Total:.2f}', {Binding Total}}" />""", "SGT3015", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0}', Argument0={x:Static SystemParameters.CaptionHeight}}" />""", "SGT3201", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Value={x:Static Visibility.Visible}}" />""", "SGT3201", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={x:Static SystemParameters.CaptionHeight}}" />""", "SGT3201", 5, 12)]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize Text="{}{Who} {Count}"><sgt:Arg Name="Count" Value="{Binding Count}" /><MultiBinding /></sgt:Localize></TextBlock.Text></TextBlock>""", "SGT3202", 5, 114)]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize 'Signed in as {0}', {Binding UserName}}}" />""", "SGT3016", 5, 12)]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize '{}{Who} signed in', {sgt:Arg Who, {Binding UserName}}}}" />""", "SGT3016", 5, 12)]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize Value={Binding State}}}" />""", "SGT3016", 5, 12)]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}}}" />""", "SGT3016", 5, 12)]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Plural Text=\{0\} file, PluralText=\{0\} files, Count={Binding FileCount}}}" />""", "SGT3016", 5, 12)]
    [Arguments("""<TextBox Text="{Binding Source={sgt:Localize Open}, Mode=TwoWay}" />""", "SGT3017", 5, 10)]
    [Arguments("""<TextBox Text="{Binding Source={sgt:Localize Open}, Mode=OneWayToSource}" />""", "SGT3017", 5, 10)]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, NullText='{}{0} files'}" />""", "SGT3018", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, NullText='None {yet}'}" />""", "SGT3018", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, NullText={Binding Hint}}" />""", "SGT3008", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Open, NullText=None}" />""", "SGT3008", 5, 12)]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize Text="{}{0} files" Value="{sgt:Localize '{}{Nope}'}" /></TextBlock.Text></TextBlock>""", "SGT3002", 5, 61)]
    public void Run_When_TheXamlHasTheProblem_Then_TheDiagnosticIsReportedAtTheUsage(string body, string id, int line, int column)
    {
        var result = WpfGeneratorHarness.Run(new WpfTestProject().AddControl("Main", body));

        result.Ids.Should().Equal(new[] { id }, WpfHarnessResult.Describe(result.GeneratorDiagnostics));
        ExtensionsTest.Position(result.GeneratorDiagnostics.Single()).Should().Be((File, line, column));
    }

    [Test]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Done} of {Total}', {Binding Done}, {Binding Sub.Total}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Done} of {Total}', {Binding Path=Done}, {Binding ElementName=Box, Path=Text.Total}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who} {Other}', {sgt:Arg Who, {Binding A}}, {sgt:Arg Name=Other, Value={Binding B}}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who} signed in', {sgt:Arg Who, {Binding}}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize 'Signed in as {0}', Argument0={Binding UserName}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize 'Signed in as {0}', Argument0=Carol}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0} {1}', {Binding A}, Argument1={Binding B}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize Open, Context=Menu, Domain=Other}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize Value={Binding Status}, Context=Short}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize 'Status: {0}', Value={Binding Status}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{Count} file', '{}{Count} files', {Binding Count}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{Done} of {Total} file', '{}{Done} of {Total} files', {Binding Done}, {Binding Total}, Count=Total}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{Total} file', '{}{Total} files', Count={Binding Total}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural 'One file', 'Many files', Count=3}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, NullText='No files yet'}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{Count} file', '{}{Count} files', {Binding Count}, NullText='No files yet', Context=Disk}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, NullText=''}" />""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Plural Text="{}{Count} file" PluralText="{}{Count} files" NullText="No files yet"><Binding Path="Count" /></sgt:Plural></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Total:N2} or {Total:N2}', {Binding Total}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0}', {x:Static SystemParameters.CaptionHeight}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0}', Argument0={Binding Source={x:Static SystemParameters.CaptionHeight}}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0}', {Binding Tag, RelativeSource={RelativeSource Self}}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Tag}', {TemplateBinding Tag}}" />""")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize Open}}" />""")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize 'Signed in as {0}', Carol}}" />""")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize '{}{Who} signed in', {sgt:Arg Who, Carol}}}" />""")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Plural '{}{Done} of {Total} file', '{}{Done} of {Total} files', {sgt:Arg Done, 2}, {sgt:Arg Total, 5}, Count=Total}}" />""")]
    [Arguments("""<TextBox Text="{Binding Mode=TwoWay, Source={sgt:Localize Open}}" />""")]
    [Arguments("""<TextBox Text="{Binding Source={sgt:Localize Open}, Mode=OneWay}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0} signed in', {sgt:Localize Carol}}" />""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize Text="{}{UserName} has {Balance:N2}"><Binding Path="UserName" /><Binding Path="Balance" /></sgt:Localize></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:LocalizeExtension Text="{}{Who} has {Count}"><sgt:Arg Name="Who" Value="{Binding}" /><sgt:Arg Name="Count"><sgt:Arg.Value><MultiBinding /></sgt:Arg.Value></sgt:Arg></sgt:LocalizeExtension></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize><sgt:Localize.Text>Cancel</sgt:Localize.Text></sgt:Localize></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize Text="{}{0} {1}"><sgt:Localize.Arguments><Binding Path="A" /><MultiBinding /></sgt:Localize.Arguments></sgt:Localize></TextBlock.Text></TextBlock>""")]
    [Arguments("""<Style TargetType="TextBlock"><Setter Property="ToolTip" Value="{sgt:Localize '{}{Done} files', {Binding Done}}" /></Style>""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '\{0} files', {Binding Count}}" />""")]
    [Arguments("""<TextBlock d:Text="{sgt:Localize '{}{Nope}'}" xmlns:d="http://schemas.microsoft.com/expression/blend/2008" />""")]
    [Arguments("""<TextBlock Text="{other:Localize '{}{Nope}'}" xmlns:other="http://example.com/other" />""")]
    public void Run_When_TheXamlIsRight_Then_NothingIsReported(string body)
    {
        var result = WpfGeneratorHarness.Run(new WpfTestProject().AddControl("Main", body));

        result.GeneratorDiagnostics.Should().BeEmpty(WpfHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    public void Run_When_AQuotedTextEscapesItsFirstBraceWithABackslash_Then_ItIsANamedText()
    {
        var result = WpfGeneratorHarness.Run(new WpfTestProject().AddControl("Main", """<TextBlock Text="{sgt:Localize '\{Done} files', {Binding Total}}" />"""));

        result.Ids.Should().BeEquivalentTo("SGT3003", "SGT3002");
    }

    [Test]
    public void Run_When_AnElementArgumentHasNoName_Then_SGT3006IsAtTheElement()
    {
        var body = "<TextBlock>\n  <TextBlock.Text>\n    <sgt:Localize Text=\"{}{Who} signed in\">\n      <Binding />\n    </sgt:Localize>\n  </TextBlock.Text>\n</TextBlock>";

        var result = WpfGeneratorHarness.Run(new WpfTestProject().AddControl("Main", body));

        result.Ids.Should().Equal("SGT3006");
        ExtensionsTest.Position(result.GeneratorDiagnostics.Single()).Should().Be((File, 8, 8));
    }

    [Test]
    public void Run_When_TheCountIsNotAWholeNumber_Then_SGT3011SaysItIsNeitherANameNorAWholeNumber()
    {
        var result = WpfGeneratorHarness.Run(new WpfTestProject().AddControl("Main", """<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count=2.5}" />"""));

        result.Ids.Should().Equal(new[] { "SGT3011" }, WpfHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().EndWith("has Count='2.5', which is neither an argument name nor a whole number");
    }

    [Test]
    public void Run_When_ABoundCountIsOnATranslationSource_Then_SGT3016SaysItShowsNothingOrItsNullText()
    {
        var result = WpfGeneratorHarness.Run(new WpfTestProject().AddControl("Main", """<TextBlock Text="{Binding Source={sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, NullText='No files yet'}}" />"""));

        result.Ids.Should().Equal(new[] { "SGT3016" }, WpfHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain("is not bound, because the Source of a binding keeps no bindings of its own, so it shows nothing, or its NullText;");
    }

    [Test]
    public void Run_When_AFileHasManyProblems_Then_EachIsReported()
    {
        var body = """
            <StackPanel>
                <TextBlock Text="{sgt:Localize '{}{Done} of {Total}', {Binding Done}}" />
                <TextBlock Text="{sgt:Plural 'One', 'Many'}" />
                <TextBlock Text="{sgt:Localize Open}" />
            </StackPanel>
            """;

        var result = WpfGeneratorHarness.Run(new WpfTestProject().AddControl("Main", body));

        result.Ids.Should().Equal("SGT3002", "SGT3011");
        result.GeneratorDiagnostics.Select(x => ExtensionsTest.Position(x).Line).Should().Equal(6, 7);
    }
}
