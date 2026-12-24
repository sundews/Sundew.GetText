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
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize Text="{}{Who} {Count}"><sgt:Arg Placeholder="Count" Value="{Binding Count}" /><MultiBinding /></sgt:Localize></TextBlock.Text></TextBlock>""", "SGT3202", 5, 121)]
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
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, Converter={StaticResource StatusToText}}" />""", "SGT3019", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, ConverterParameter=Short}" />""", "SGT3019", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Open, Converter={StaticResource StatusToText}}" />""", "SGT3020", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Open, ConverterParameter=Short}" />""", "SGT3021", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Value={Binding Status}, Converter=StatusToText}" />""", "SGT3022", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Value={Binding Status}, Converter={Binding StatusConverter}}" />""", "SGT3022", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Value={Binding Status}, Converter={StaticResource StatusToText}, ConverterParameter={Binding Mode}}" />""", "SGT3022", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Value={Binding Status}, Converter={DynamicResource StatusToText}}" />""", "SGT3022", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Value={Binding Status}, Converter={StaticResource StatusToText}, ConverterParameter={DynamicResource Short}}" />""", "SGT3022", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Hello, Value={Binding Status}, Converter={StaticResource StatusToText}}" />""", "SGT3020", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize 'Status: {0}', {Binding Other}, Value={Binding Status}, Converter={StaticResource StatusToText}}" />""", "SGT3020", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize 'Status: {0}', Argument0={Binding Other}, Value={Binding Status}, Converter={StaticResource StatusToText}}" />""", "SGT3020", 5, 12)]
    public void Run_When_TheXamlHasTheProblem_Then_TheDiagnosticIsReportedAtTheUsage(string body, string id, int line, int column)
    {
        var result = WpfGeneratorHarness.Run(new WpfTestProject().AddControl("Main", body));

        result.Ids.Should().Equal(new[] { id }, WpfHarnessResult.Describe(result.GeneratorDiagnostics));
        ExtensionsTest.Position(result.GeneratorDiagnostics.Single()).Should().Be((File, line, column));
    }

    [Test]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Done} of {Total}', {Binding Done}, {Binding Sub.Total}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Done} of {Total}', {Binding Path=Done}, {Binding ElementName=Box, Path=Text.Total}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who} {Other}', {sgt:Arg Who, {Binding A}}, {sgt:Arg Placeholder=Other, Value={Binding B}}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who} signed in', {sgt:Arg Who, {Binding}}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize 'Signed in as {0}', Argument0={Binding UserName}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0} by {Author}', {Binding Title}, {Binding Author}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0} by {Author}', {sgt:Arg 0, {Binding Title}}, {Binding Author}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0} by {Author}', Argument1={Binding Author}, Value={Binding Title}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Author} wrote {1}', {Binding Author}, {Binding Title}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{Total} file', '{}{Total} files', Count={sgt:Arg Total, {Binding}}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Text} signed in', {Binding Text, Source={sgt:Localize Carol}}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who} signed in', {sgt:Arg ' Who ', {Binding}}}" />""")]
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
    [Arguments("""<TextBlock><TextBlock.Text><sgt:LocalizeExtension Text="{}{Who} has {Count}"><sgt:Arg Placeholder="Who" Value="{Binding}" /><sgt:Arg Placeholder="Count"><sgt:Arg.Value><MultiBinding /></sgt:Arg.Value></sgt:Arg></sgt:LocalizeExtension></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize><sgt:Localize.Text>Cancel</sgt:Localize.Text></sgt:Localize></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize Text="{}{0} {1}"><sgt:Localize.Arguments><Binding Path="A" /><MultiBinding /></sgt:Localize.Arguments></sgt:Localize></TextBlock.Text></TextBlock>""")]
    [Arguments("""<Style TargetType="TextBlock"><Setter Property="ToolTip" Value="{sgt:Localize '{}{Done} files', {Binding Done}}" /></Style>""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '\{0} files', {Binding Count}}" />""")]
    [Arguments("""<TextBlock d:Text="{sgt:Localize '{}{Nope}'}" xmlns:d="http://schemas.microsoft.com/expression/blend/2008" />""")]
    [Arguments("""<TextBlock Text="{other:Localize '{}{Nope}'}" xmlns:other="http://example.com/other" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize Value={Binding Status}, Converter={StaticResource StatusToText}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize Value={Binding Status}, Converter={StaticResource StatusToText}, ConverterParameter=Short}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize Value={Binding Status}, Converter={x:Static Converters.Status}, ConverterParameter={x:Static Converters.Short}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize 'Status: {0}', Value={Binding Status}, Converter={StaticResource StatusToText}}" />""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize Value="{Binding Status}"><sgt:Localize.Converter><StaticResource ResourceKey="StatusToText" /></sgt:Localize.Converter></sgt:Localize></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize Value=Done, Converter={StaticResource StatusToText}}}" />""")]
    [Arguments("""<Style TargetType="TextBlock"><Setter Property="Text" Value="{sgt:Localize Value={Binding Status}, Converter={StaticResource StatusToText}}" /></Style>""")]
    public void Run_When_TheXamlIsRight_Then_NothingIsReported(string body)
    {
        var result = WpfGeneratorHarness.Run(new WpfTestProject().AddControl("Main", body));

        result.GeneratorDiagnostics.Should().BeEmpty(WpfHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    [Arguments("""{sgt:Localize '{}{Who} signed in', Carol}""", "No name for the argument Carol in '{Who} signed in': a literal value has no name; it fills only the hole {0}, and a named hole without its argument stays visible, so name it with {sgt:Arg Placeholder, ...}")]
    [Arguments("""{sgt:Localize '{}{Who} signed in', {sgt:Arg Value=Carol}}""", "No name for the argument {sgt:Arg Value=Carol} in '{Who} signed in': it has no Placeholder; it fills only the hole {0}, and a named hole without its argument stays visible, so name it with {sgt:Arg Placeholder, ...}")]
    [Arguments("""{sgt:Localize '{}{Who} signed in', {sgt:Arg '  ', Carol}}""", "it has no Placeholder; it fills only the hole {0}")]
    [Arguments("""{sgt:Localize '{}{Who} signed in', {sgt:Arg {x:Static Names.Who}, Carol}}""", "its Placeholder is not a text; the build cannot check which hole it fills; write the name as a text, as in {sgt:Arg Placeholder, ...}")]
    [Arguments("""{sgt:Localize '{}{Who} signed in', Argument1={Binding}}""", "No name for Argument1={Binding} in '{Who} signed in': the binding has no path; it fills only the hole {1}, and a named hole without its argument stays visible, so name it with {sgt:Arg Placeholder, ...}")]
    [Arguments("""{sgt:Localize '{}{Text} signed in', {Binding Source={sgt:Localize Carol}}}""", "the binding has no path; it fills only the hole {0}")]
    [Arguments("""{sgt:Plural '{}{Count} file', '{}{Count} files', 3}""", "No name for the argument 3 in '{Count} file'/'{Count} files': a literal value has no name; it fills only the hole {0}")]
    public void Run_When_AnArgumentOfANamedTextHasNoName_Then_SGT3006SaysItHasOnlyItsNumber(string usage, string message)
    {
        var result = WpfGeneratorHarness.Run(new WpfTestProject().AddControl("Main", "<TextBlock Text=\"" + usage + "\" />"));

        result.Ids.Should().Equal(new[] { "SGT3006" }, WpfHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain(message);
    }

    [Test]
    [Arguments("""{sgt:Localize '{}{Title} by {0}', {Binding}}""", "'{Title} by {0}' is shown as written, with its holes unfilled: {0} is hole 1 of the text, counted from 0; name it, or give it that number for an argument without a name")]
    [Arguments("""{sgt:Localize '{}{Title} by {0 }', {Binding}}""", "'{Title} by {0 }' is shown as written, with its holes unfilled: {0 } is hole 1 of the text")]
    [Arguments("""{sgt:Localize '{}{0} {01} {Title} by {2}', {Binding}}""", "'{0} {01} {Title} by {2}' is shown as written, with its holes unfilled: {2} is hole 3 of the text")]
    [Arguments("""{sgt:Plural '{}{Done} file', '{}{Done} of {2} files', {Binding Done}, 7, Count=Done}""", "'{Done} file'/'{Done} of {2} files' is shown as written, with its holes unfilled: {2} is hole 1 of the text")]
    public void Run_When_ANumberedHoleIsNotAtItsNumber_Then_SGT3024SaysThatTheTextIsShownAsWritten(string usage, string message)
    {
        var result = WpfGeneratorHarness.Run(new WpfTestProject().AddControl("Main", "<TextBlock Text=\"" + usage + "\" />"));

        result.Ids.Should().Equal(new[] { "SGT3024" }, WpfHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().StartWith(message);
    }

    [Test]
    [Arguments("""{sgt:Localize '{}{Title} by {1}', {Binding Title}}""", "{1} in '{Title} by {1}' has no argument, so it shows nothing; add an argument with its number, or name it")]
    [Arguments("""{sgt:Localize '{}{0} by {1}', {Binding Title}}""", "{1} in '{0} by {1}' has no argument, so it shows nothing; add an argument with its number, or name it")]
    [Arguments("""{sgt:Localize '{}{0} {1}', {Binding A}, Value={Binding B}}""", "{1} in '{0} {1}' has no argument, so it shows nothing; add an argument with its number, or name it")]
    [Arguments("""{sgt:Localize '{}{0} by {Author}', {Binding Author}}""", "{0} in '{0} by {Author}' shows the argument {Binding Author}, which {Author} shows too; add an argument with its number, or name it")]
    [Arguments("""{sgt:Plural '{}{0} file in {Folder}', '{}{0} files in {Folder}', {Binding Folder}, Count={Binding Total}}""", "shows the argument {Binding Folder}, which {Folder} shows too; the count is {0} only in a plural without arguments and names, so write {Total} for it, and name the other holes")]
    [Arguments("""{sgt:Plural '{}{0} of {1} file', '{}{0} of {1} files', Count={Binding}}""", "{1} in '{0} of {1} file'/'{0} of {1} files' has no argument, so the text is shown as written; the count is {0} only in a plural without arguments and names, so write {Count} for it, with Count={sgt:Arg Count, ...}, and name the other holes")]
    public void Run_When_ANumberedHoleHasNoArgumentOfItsOwn_Then_SGT3025SaysWhatItShows(string usage, string message)
    {
        var result = WpfGeneratorHarness.Run(new WpfTestProject().AddControl("Main", "<TextBlock Text=\"" + usage + "\" />"));

        result.Ids.Should().Equal(new[] { "SGT3025" }, WpfHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().Severity.Should().Be(Microsoft.CodeAnalysis.DiagnosticSeverity.Warning);
        result.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain(message);
    }

    [Test]
    [Arguments("""{sgt:Localize '{}{0} by {Author}', Carol}""", "{Author}")]
    [Arguments("""{sgt:Plural '{}{0} of {Total} file', '{}{0} of {Total} files', 3}""", "{Total}")]
    public void Run_When_TheUnnamedArgumentFillsANumberedHole_Then_TheNamedHoleIsReportedToo(string usage, string hole)
    {
        var result = WpfGeneratorHarness.Run(new WpfTestProject().AddControl("Main", "<TextBlock Text=\"" + usage + "\" />"));

        result.Ids.Should().BeEquivalentTo(new[] { "SGT3006", "SGT3002" }, WpfHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single(x => x.Id == "SGT3002").GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().StartWith(hole + " in ");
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
    [Arguments("""Converter={Binding StatusConverter}""", "Converter={Binding StatusConverter} of {Localize} is a binding, which WPF can only set on a dependency property, so the XAML fails when it loads;")]
    [Arguments("""Converter={StaticResource StatusToText}, ConverterParameter={Binding Mode}""", "ConverterParameter={Binding Mode} of {Localize} is a binding, which WPF can only set on a dependency property, so the XAML fails when it loads;")]
    [Arguments("""Converter={DynamicResource StatusToText}""", "Converter={DynamicResource StatusToText} of {Localize} is a dynamic resource, which WPF can only set on a dependency property, so the XAML fails when it loads;")]
    public void Run_When_TheConverterOrItsParameterIsABindingOrADynamicResource_Then_SGT3022SaysTheXamlFailsWhenItLoads(string converter, string message)
    {
        var result = WpfGeneratorHarness.Run(new WpfTestProject().AddControl("Main", """<TextBlock Text="{sgt:Localize Value={Binding Status}, """ + converter + """}" />"""));

        result.Ids.Should().Equal(new[] { "SGT3022" }, WpfHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain(message);
    }

    [Test]
    [Arguments("""<TextBlock Text="{sgt:Localize Hello, Value={Binding Status}, Converter={StaticResource StatusToText}}" />""", "{Localize} has a Converter, but its text 'Hello' has no {0} that shows the Value, so the converter is never called; add {0} to the text, or remove the text to show the Value alone")]
    [Arguments("""<TextBlock Text="{sgt:Localize 'Status: {0}', {Binding Other}, Value={Binding Status}, Converter={StaticResource StatusToText}}" />""", "{Localize} has a Converter, but argument 0 fills {0} instead of the Value, so the converter is never called; remove argument 0, or the Value and the Converter")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize Converter={StaticResource StatusToText}}}" />""", "{Localize} has a Converter, but no Value, so the converter is never called; set a constant Value, such as Value=Done, as a binding's Source binds nothing")]
    public void Run_When_TheConvertedValueIsNeverShown_Then_SGT3020SaysWhy(string body, string message)
    {
        var result = WpfGeneratorHarness.Run(new WpfTestProject().AddControl("Main", body));

        result.Ids.Should().Equal(new[] { "SGT3020" }, WpfHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Be(message);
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
