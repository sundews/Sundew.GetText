// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TextChecksTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------
namespace Sundew.GetText.Avalonia.Generator.Tests;

using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.Avalonia.Generator.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Every diagnostic of the Avalonia generator, positive and negative, with its file, line and column.
/// </summary>
public class TextChecksTest
{
    private const string File = "C:/Probe/Views/Main.axaml";

    [Test]
    public void Run_When_TheXamlIsNotXml_Then_SGT3001WarnsAtTheError()
    {
        var project = new AvaloniaTestProject();
        project.XamlFiles.Add(new XamlFile(File, "<UserControl>\n  <TextBlock>\n</UserControl>"));

        var result = AvaloniaGeneratorHarness.Run(project);

        result.Ids.Should().Equal("SGT3001");
        ExtensionsTest.Position(result.GeneratorDiagnostics.Single()).Should().Be((File, 3, 3));
    }

    [Test]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Done} of {Total}', {Binding Done}}" />""", "SGT3002", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Done} files', {Binding Done}, {Binding Total}}" />""", "SGT3003", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Done}', {Binding A.Done}, {CompiledBinding B.Done}}" />""", "SGT3004", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who}', {sgt:Arg Who, {Binding A}}, {sgt:Arg Who, {Binding B}}}" />""", "SGT3005", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who} signed in', {Binding}}" />""", "SGT3006", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who} signed in', {Binding !IsOn}}" />""", "SGT3006", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who} signed in', Carol}" />""", "SGT3006", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who} signed in', {sgt:Localize Carol}}" />""", "SGT3006", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize 'Open'" />""", "SGT3008", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Open, Nope=1}" />""", "SGT3008", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Open, Argument10=1}" />""", "SGT3008", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0} {1}', {Binding A}, Argument0={Binding B}}" />""", "SGT3008", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{Done} of {Total} file', '{}{Done} of {Total} files', {Binding Done}, {Binding Total}}" />""", "SGT3011", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{Count} file', '{}{Count} files', {Binding Count}}" />""", "SGT3011", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Argument0={Binding Count}}" />""", "SGT3011", 5, 12)]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Plural 'One file', '{}{0} files', 3}}" />""", "SGT3011", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{Done} file', '{}{Done} files', {Binding Done}, Count=Nope}" />""", "SGT3011", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Plural 'One file', 'Many files'}" />""", "SGT3011", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Total:N2} or {Total:N0}', {Binding Total}}" />""", "SGT3014", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Total:.2f}', {Binding Total}}" />""", "SGT3015", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Total:,d}', {Binding Total}}" />""", "SGT3015", 5, 12)]
    [Arguments("""<TextBlock Text="{Binding Text, Source={sgt:Localize Open}}" />""", "SGT3302", 5, 12)]
    [Arguments("""<TextBlock Text="{CompiledBinding Path=Text, Source={sgt:Plural One, Many, Count=2}}" />""", "SGT3302", 5, 12)]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize 'Signed in as {0}', {Binding UserName}}}" />""", "SGT3016", 5, 12)]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize 'Signed in as {0}', Argument0={CompiledBinding UserName}}}" />""", "SGT3016", 5, 12)]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize '{}{Who} signed in', {sgt:Arg Who, {Binding UserName}}}}" />""", "SGT3016", 5, 12)]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize Value={Binding State}}}" />""", "SGT3016", 5, 12)]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}}}" />""", "SGT3016", 5, 12)]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Plural Text=\{0\} file, PluralText=\{0\} files, Count={Binding FileCount}}}" />""", "SGT3016", 5, 12)]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Plural Text='\{0} file', PluralText='\{0} files', Count={Binding FileCount}}}" />""", "SGT3016", 5, 12)]
    [Arguments("""<TextBox Text="{Binding Source={sgt:Localize Open}, Mode=TwoWay}" />""", "SGT3017", 5, 10)]
    [Arguments("""<TextBox Text="{Binding Source={sgt:Localize Open}, Mode=OneWayToSource}" />""", "SGT3017", 5, 10)]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, NullText='{}{0} files'}" />""", "SGT3018", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, NullText='None {yet}'}" />""", "SGT3018", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, NullText={Binding Hint}}" />""", "SGT3008", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Open, NullText=None}" />""", "SGT3008", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, Converter={StaticResource StatusToText}}" />""", "SGT3019", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, ConverterParameter=Short}" />""", "SGT3019", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Open, Converter={StaticResource StatusToText}}" />""", "SGT3020", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Open, ConverterParameter=Short}" />""", "SGT3021", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Value={Binding Status}, Converter=StatusToText}" />""", "SGT3022", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Value={Binding Status}, Converter={Binding StatusConverter}}" />""", "SGT3022", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Value={Binding Status}, Converter={StaticResource StatusToText}, ConverterParameter={Binding Mode}}" />""", "SGT3022", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize Hello, Value={Binding Status}, Converter={StaticResource StatusToText}}" />""", "SGT3020", 5, 12)]
    [Arguments("""<TextBlock Text="{sgt:Localize 'Status: {0}', {Binding Other}, Value={Binding Status}, Converter={StaticResource StatusToText}}" />""", "SGT3020", 5, 12)]
    public void Run_When_TheXamlHasTheProblem_Then_TheDiagnosticIsReportedAtTheUsage(string body, string id, int line, int column)
    {
        var result = AvaloniaGeneratorHarness.Run(new AvaloniaTestProject().AddControl("Main", body));

        result.Ids.Should().Equal(new[] { id }, AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
        ExtensionsTest.Position(result.GeneratorDiagnostics.Single()).Should().Be((File, line, column));
    }

    [Test]
    [Arguments("""{sgt:Plural Value={Binding Files}}""", """a plural has no Value; write Count={Binding FileCount} for the number, or, for a finished plural from C#, use {Binding Files.Text} instead of {Plural}""")]
    [Arguments("""{sgt:Plural '{}{0} file', '{}{0} files', Value={Binding FileCount}}""", """a plural has no Value; write Count={Binding FileCount} for the number, or, for a finished plural from C#, use {Binding Files.Text} instead of {Plural}""")]
    [Arguments("""{sgt:Plural '{}{0} file', '{}{0} files', Value=3}""", """a plural has no Value; write Count={Binding FileCount} for the number, or, for a finished plural from C#, use {Binding Files.Text} instead of {Plural}""")]
    [Arguments("""{sgt:Localize {Binding Caption}}""", """Text is the source text and cannot be bound; write Value={Binding Caption} instead""")]
    [Arguments("""{sgt:Localize Text={Binding Caption, Mode=OneWay}}""", """Text is the source text and cannot be bound; write Value={Binding Caption, Mode=OneWay} instead""")]
    [Arguments("""{sgt:Localize '{Binding Caption}'}""", """Text is the source text and cannot be bound; write Value={Binding Caption} instead""")]
    [Arguments("""{sgt:Localize {CompiledBinding Caption}}""", """Text is the source text and cannot be bound; write Value={CompiledBinding Caption} instead""")]
    [Arguments("""{sgt:Localize {ReflectionBinding Caption}}""", """Text is the source text and cannot be bound; write Value={ReflectionBinding Caption} instead""")]
    [Arguments("""{sgt:Localize {TemplateBinding Tag}}""", """Text is the source text and cannot be bound; write Value={TemplateBinding Tag} instead""")]
    [Arguments("""{sgt:Localize {StaticResource Caption}}""", """Text is the source text and cannot be {StaticResource Caption}; write Value={StaticResource Caption} instead""")]
    [Arguments("""{sgt:Localize {x:Static Names.Caption}}""", """Text is the source text and cannot be {x:Static Names.Caption}; write Value={x:Static Names.Caption} instead""")]
    [Arguments("""{sgt:Localize {DynamicResource Caption}}""", """Text is the source text and cannot be {DynamicResource Caption}; write Value={DynamicResource Caption} instead""")]
    [Arguments("""{sgt:Localize {x:Null}}""", """Text is the source text and cannot be {x:Null}""")]
    [Arguments("""{sgt:Localize {sgt:Localize Open}}""", """Text is the source text and cannot be {sgt:Localize Open}""")]
    [Arguments("""{sgt:Plural {Binding Files}, '{}{0} files', Count=2}""", """Text is the source text and cannot be bound; for a finished plural from C#, use {Binding Files.Text} instead of {Plural}""")]
    [Arguments("""{sgt:Plural Text='{}{0} file', PluralText={Binding Files}, Count=2}""", """PluralText is the source text and cannot be bound; for a finished plural from C#, use {Binding Files.Text} instead of {Plural}""")]
    [Arguments("""{sgt:Plural {Binding One}, {Binding Many}, Count=2}""", """Text is the source text and cannot be bound; for a finished plural from C#, use {Binding Files.Text} instead of {Plural}; PluralText is the source text and cannot be bound""")]
    [Arguments("""{sgt:Plural {StaticResource One}, '{}{0} files', Count=2}""", """Text is the source text and cannot be {StaticResource One}""")]
    [Arguments("""{sgt:Localize Open, Context={Binding Kind}}""", """Context takes a written text and cannot be bound""")]
    [Arguments("""{sgt:Localize Open, Domain={x:Static Names.Domain}}""", """Domain takes a written text and cannot be {x:Static Names.Domain}""")]
    [Arguments("""{sgt:Plural '{}{0} file', '{}{0} files', Count=2, NullText={Binding Hint}}""", """NullText takes a written text and cannot be bound""")]
    [Arguments("""{sgt:Localize '{Binding UserName} signed in'}""", """{Localize} on 'Text' could not be read: {Binding UserName} cannot stand inside a text; write '{}{UserName} signed in' and add {Binding UserName} as an argument""")]
    [Arguments("""{sgt:Localize 'Hello {Binding UserName}'}""", """{Binding UserName} cannot stand inside a text; write 'Hello {UserName}' and add {Binding UserName} as an argument""")]
    [Arguments("""{sgt:Localize '{}{Binding A.UserName, Mode=OneWay} signed in', Context=Menu}""", """write '{}{UserName} signed in' and add {Binding A.UserName, Mode=OneWay} as an argument""")]
    [Arguments("""{sgt:Localize Text='It\'s {Binding Done} of {Binding Total}'}""", """{Binding Done}, {Binding Total} cannot stand inside a text; write 'It\'s {Done} of {Total}' and add {Binding Done}, {Binding Total} as arguments""")]
    [Arguments("""{sgt:Localize 'Hello {StaticResource Name}'}""", """{StaticResource Name} cannot stand inside a text; write 'Hello {Value}' and add {sgt:Arg Value, {StaticResource Name}} as an argument""")]
    [Arguments("""{sgt:Plural '{Binding FileCount} file', '{Binding FileCount} files', Count={Binding FileCount}}""", """{Binding FileCount} cannot stand inside a text; write '{}{FileCount} file' and '{}{FileCount} files'""")]
    [Arguments("""{sgt:Plural 'One file in {Binding Folder}', '{}{0} files in {Binding Folder}', Count={Binding FileCount}}""", """{Binding Folder} cannot stand inside a text; write 'One file in {Folder}' and '{}{0} files in {Folder}', and add {Binding Folder} as an argument""")]
    [Arguments("""{sgt:Localize {Binding Caption}, {Binding UserName}}""", """Text is the source text and cannot be bound; a text that is known only at run time gets its arguments in C#, as in SignedIn = manager.Format(Texts.Domain, pattern), and is shown with {Binding SignedIn.Text}""")]
    [Arguments("""{sgt:Localize {Binding Caption}, Value={Binding Status}}""", """Text is the source text and cannot be bound; a text that is known only at run time gets its arguments in C#, as in SignedIn = manager.Format(Texts.Domain, pattern), and is shown with {Binding SignedIn.Text}""")]
    [Arguments("""{sgt:Localize Argument0={Binding UserName}, Text={StaticResource Pattern}}""", """Text is the source text and cannot be {StaticResource Pattern}; a text that is known only at run time gets its arguments in C#, as in SignedIn = manager.Format(Texts.Domain, pattern), and is shown with {Binding SignedIn.Text}""")]
    [Arguments("""{sgt:Localize {x:Null}, {Binding UserName}}""", """Text is the source text and cannot be {x:Null}""")]
    [Arguments("""{sgt:Localize '{0} files', 3}""", """Text '{0} files' starts with '{', which XAML reads as a markup extension; write '{}{0} files' for a text""")]
    [Arguments("""{sgt:Localize '{Files}', {Binding Files}}""", """write '{}{Files}' for a text""")]
    [Arguments("""{sgt:Localize '{Binding} of {Total}', {Binding Total}}""", """write '{}{Binding} of {Total}' for a text""")]
    [Arguments("""{sgt:Localize '{Static}', 3}""", """write '{}{Static}' for a text""")]
    public void Run_When_AValueIsWrittenWhereATextOrCountBelongs_Then_SGT3008SaysWhatToWrite(string usage, string message)
    {
        var result = AvaloniaGeneratorHarness.Run(new AvaloniaTestProject().AddControl("Main", "<TextBlock Text=\"" + usage + "\" />"));

        result.Ids.Should().Equal(new[] { "SGT3008" }, AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().EndWith(message);
    }

    [Test]
    [Arguments("""<sgt:Localize Text="{Binding Caption}" />""", "Text is the source text and cannot be bound; write Value={Binding Caption} instead")]
    [Arguments("""<sgt:Localize><sgt:Localize.Text><Binding Path="Caption" /></sgt:Localize.Text></sgt:Localize>""", "Text is the source text and cannot be bound; give the binding as the Value instead")]
    [Arguments("""<sgt:Localize Text="{Binding UserName} signed in" />""", "{Localize} on 'Text' could not be read: {Binding UserName} cannot stand inside a text; write \"{}{UserName} signed in\" and add {Binding UserName} as an argument")]
    [Arguments("""<sgt:Localize Text="{Binding Pattern}"><Binding Path="UserName" /></sgt:Localize>""", "{Localize} on 'Text' could not be read: Text is the source text and cannot be bound; a text that is known only at run time gets its arguments in C#, as in SignedIn = manager.Format(Texts.Domain, pattern), and is shown with {Binding SignedIn.Text}")]
    [Arguments("""<sgt:Localize><sgt:Localize.Text><x:Null /></sgt:Localize.Text></sgt:Localize>""", "Text is the source text and cannot be an element")]
    [Arguments("""<sgt:Plural Text="One file" PluralText="Many files"><sgt:Plural.Value><Binding Path="Files" /></sgt:Plural.Value></sgt:Plural>""", "a plural has no Value; write Count={Binding FileCount} for the number, or, for a finished plural from C#, use {Binding Files.Text} instead of {Plural}")]
    public void Run_When_AnElementHasAValueWhereATextOrCountBelongs_Then_SGT3008SaysWhatToWrite(string element, string message)
    {
        var result = AvaloniaGeneratorHarness.Run(new AvaloniaTestProject().AddControl("Main", "<TextBlock><TextBlock.Text>" + element + "</TextBlock.Text></TextBlock>"));

        result.Ids.Should().Equal(new[] { "SGT3008" }, AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().EndWith(message);
    }

    [Test]
    public void Run_When_AnExtensionIsTheContentOfAnElement_Then_SGT3008NamesNoProperty()
    {
        var result = AvaloniaGeneratorHarness.Run(new AvaloniaTestProject().AddControl("Main", """<Button><sgt:Localize Text="{Binding Caption}" /></Button>"""));

        result.Ids.Should().Equal(new[] { "SGT3008" }, AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().StartWith("{Localize} could not be read: Text is the source text");
    }

    [Test]
    [Arguments("{sgt:Localize 'Write {{Binding Name}} for {0}', {Binding UserName}}")]
    [Arguments("{sgt:Localize '{}{local:0.0 kg}', {sgt:Arg local, {Binding Weight}}}")]
    public void Run_When_ATextHasABraceThatStartsNoExtension_Then_NothingIsReported(string usage)
    {
        var result = AvaloniaGeneratorHarness.Run(new AvaloniaTestProject().AddControl("Main", "<TextBlock xmlns:local=\"clr-namespace:Probe\" Text=\"" + usage + "\" />"));

        result.GeneratorDiagnostics.Should().BeEmpty(AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    [Arguments("{sgt:Localize Value={Binding Pattern}, Argument0={Binding UserName}}")]
    [Arguments("{sgt:Localize Argument1={Binding UserName}}")]
    public void Run_When_ArgumentsHaveNoText_Then_SGT3026WarnsThatTheyAreNotShown(string usage)
    {
        var result = AvaloniaGeneratorHarness.Run(new AvaloniaTestProject().AddControl("Main", "<TextBlock Text=\"" + usage + "\" />"));

        result.Ids.Should().Equal(new[] { "SGT3026" }, AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().Severity.Should().Be(Microsoft.CodeAnalysis.DiagnosticSeverity.Warning);
        result.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().StartWith("{Localize} has arguments but no Text, so they are not shown;");
    }

    [Test]
    [Arguments("""{sgt:Localize '{}{Who} signed in', Carol}""", "No name for the argument Carol in '{Who} signed in': a literal value has no name; it fills only the hole {0}, and a named hole without its argument stays visible, so name it with {sgt:Arg Placeholder, ...}")]
    [Arguments("""{sgt:Localize '{}{Who} signed in', {sgt:Arg Value=Carol}}""", "No name for the argument {sgt:Arg Value=Carol} in '{Who} signed in': it has no Placeholder; it fills only the hole {0}, and a named hole without its argument stays visible, so name it with {sgt:Arg Placeholder, ...}")]
    [Arguments("""{sgt:Localize '{}{Who} signed in', {sgt:Arg '  ', Carol}}""", "it has no Placeholder; it fills only the hole {0}")]
    [Arguments("""{sgt:Localize '{}{Who} signed in', {sgt:Arg {x:Static Names.Who}, Carol}}""", "its Placeholder is not a text; the build cannot check which hole it fills; write the name as a text, as in {sgt:Arg Placeholder, ...}")]
    [Arguments("""{sgt:Localize '{}{Who} signed in', Argument1={Binding}}""", "No name for Argument1={Binding} in '{Who} signed in': the binding has no path; it fills only the hole {1}, and a named hole without its argument stays visible, so name it with {sgt:Arg Placeholder, ...}")]
    [Arguments("""{sgt:Localize '{}{Text} signed in', {ReflectionBinding Source={sgt:Localize Carol}}}""", "the binding has no path; it fills only the hole {0}")]
    [Arguments("""{sgt:Plural '{}{Count} file', '{}{Count} files', 3, Count=3}""", "No name for the argument 3 in '{Count} file'/'{Count} files': a literal value has no name; it fills only the hole {0}")]
    public void Run_When_AnArgumentOfANamedTextHasNoName_Then_SGT3006SaysItHasOnlyItsNumber(string usage, string message)
    {
        var result = AvaloniaGeneratorHarness.Run(new AvaloniaTestProject().AddControl("Main", "<TextBlock Text=\"" + usage + "\" />"));

        result.Ids.Should().Equal(new[] { "SGT3006" }, AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain(message);
    }

    [Test]
    [Arguments("""{sgt:Localize '{}{Title} by {0}', {Binding}}""", "'{Title} by {0}' is shown as written, with its holes unfilled: {0} is hole 1 of the text, counted from 0; name it, or give it that number for an argument without a name")]
    [Arguments("""{sgt:Localize '{}{Title} by {0 }', {Binding}}""", "'{Title} by {0 }' is shown as written, with its holes unfilled: {0 } is hole 1 of the text")]
    [Arguments("""{sgt:Localize '{}{0} {01} {Title} by {2}', {Binding}}""", "'{0} {01} {Title} by {2}' is shown as written, with its holes unfilled: {2} is hole 3 of the text")]
    [Arguments("""{sgt:Plural '{}{Done} file', '{}{Done} of {2} files', {Binding Done}, 7, Count=Done}""", "'{Done} file'/'{Done} of {2} files' is shown as written, with its holes unfilled: {2} is hole 1 of the text")]
    public void Run_When_ANumberedHoleIsNotAtItsNumber_Then_SGT3024SaysThatTheTextIsShownAsWritten(string usage, string message)
    {
        var result = AvaloniaGeneratorHarness.Run(new AvaloniaTestProject().AddControl("Main", "<TextBlock Text=\"" + usage + "\" />"));

        result.Ids.Should().Equal(new[] { "SGT3024" }, AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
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
        var result = AvaloniaGeneratorHarness.Run(new AvaloniaTestProject().AddControl("Main", "<TextBlock Text=\"" + usage + "\" />"));

        result.Ids.Should().Equal(new[] { "SGT3025" }, AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().Severity.Should().Be(Microsoft.CodeAnalysis.DiagnosticSeverity.Warning);
        result.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain(message);
    }

    [Test]
    [Arguments("""{sgt:Localize '{}{0} by {Author}', Carol}""", "{Author}")]
    [Arguments("""{sgt:Plural '{}{0} of {Total} file', '{}{0} of {Total} files', 3, Count=3}""", "{Total}")]
    public void Run_When_TheUnnamedArgumentFillsANumberedHole_Then_TheNamedHoleIsReportedToo(string usage, string hole)
    {
        var result = AvaloniaGeneratorHarness.Run(new AvaloniaTestProject().AddControl("Main", "<TextBlock Text=\"" + usage + "\" />"));

        result.Ids.Should().BeEquivalentTo(new[] { "SGT3006", "SGT3002" }, AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single(x => x.Id == "SGT3002").GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().StartWith(hole + " in ");
    }

    [Test]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Done} of {Total}', {Binding Done}, {Binding Sub.Total}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Done} of {Total}', {CompiledBinding Done}, {ReflectionBinding Sub.Total}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Done} of {Total}', {Binding Done^}, {Binding #Box.Text.Total}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who} {Other}', {sgt:Arg Who, {Binding A}}, {sgt:Arg Placeholder=Other, Value={Binding B}}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who} signed in', {sgt:Arg Who, {Binding}}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize 'Signed in as {0}', Argument0={Binding UserName}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0} by {Author}', {Binding Title}, {Binding Author}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0} by {Author}', {sgt:Arg 0, {Binding Title}}, {Binding Author}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0} by {Author}', Argument1={Binding Author}, Value={Binding Title}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Author} wrote {1}', {Binding Author}, {Binding Title}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{Total} file', '{}{Total} files', Count={sgt:Arg Total, {Binding}}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Text} signed in', {ReflectionBinding Text, Source={sgt:Localize Carol}}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Who} signed in', {sgt:Arg ' Who ', {Binding}}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize 'Signed in as {0}', Argument0=Carol}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize Open, Context=Menu, Domain=Other}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize Value={Binding Status}, Context=Short}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize 'Status: {0}', Value={Binding Status}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{Count} file', '{}{Count} files', Count={Binding Count}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{FileCount} file', '{}{FileCount} files', {TemplateBinding FileCount}, Count=FileCount}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={x:Null}, NullText='No files yet'}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{Done} of {Total} file', '{}{Done} of {Total} files', {Binding Done}, {Binding Total}, Count=Total}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural 'One file', 'Many files', Count=3}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, NullText='No files yet'}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{Count} file', '{}{Count} files', Count={Binding Count}, NullText='No files yet', Context=Disk}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, NullText=''}" />""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Plural Text="{}{Count} file" PluralText="{}{Count} files" Count="Count" NullText="No files yet"><Binding Path="Count" /></sgt:Plural></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{Tag}', {TemplateBinding Tag}}" />""")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize Open}}" />""")]
    [Arguments("""<TextBlock Text="{Binding Text, Source={sgt:Localize Open}, DataType=core:ILocalized}" xmlns:core="using:Sundew.GetText" />""")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize 'Signed in as {0}', Carol}}" />""")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize '{}{Who} signed in', {sgt:Arg Who, Carol}}}" />""")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Plural '{}{Done} of {Total} file', '{}{Done} of {Total} files', {sgt:Arg Done, 2}, {sgt:Arg Total, 5}, Count=Total}}" />""")]
    [Arguments("""<TextBox Text="{Binding Mode=TwoWay, Source={sgt:Localize Open}}" />""")]
    [Arguments("""<TextBox Text="{Binding Source={sgt:Localize Open}, Mode=OneWay}" />""")]
    [Arguments("""<TextBlock Text="{ReflectionBinding Text, Source={sgt:Localize Open}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '{}{0} signed in', {sgt:Localize Carol}}" />""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize Text="{}{UserName} has {Balance:N2}"><Binding Path="UserName" /><Binding Path="Balance" /></sgt:Localize></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize><sgt:Localize.Text>Cancel</sgt:Localize.Text></sgt:Localize></TextBlock.Text></TextBlock>""")]
    [Arguments("""<Style Selector="TextBlock"><Setter Property="ToolTip.Tip" Value="{sgt:Localize '{}{Done} files', {Binding Done}}" /></Style>""")]
    [Arguments("""<TextBlock Text="{sgt:Localize '\{0} files', {Binding Count}}" />""")]
    [Arguments("""<TextBlock d:Text="{sgt:Localize '{}{Nope}'}" xmlns:d="http://schemas.microsoft.com/expression/blend/2008" />""")]
    [Arguments("""<TextBlock Text="{other:Localize '{}{Nope}'}" xmlns:other="http://example.com/other" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize Value={Binding Status}, Converter={StaticResource StatusToText}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize Value={Binding Status}, Converter={StaticResource StatusToText}, ConverterParameter=Short}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize Value={Binding Status}, Converter={x:Static Converters.Status}, ConverterParameter={x:Static Converters.Short}}" />""")]
    [Arguments("""<TextBlock Text="{sgt:Localize 'Status: {0}', Value={Binding Status}, Converter={StaticResource StatusToText}}" />""")]
    [Arguments("""<TextBlock><TextBlock.Text><sgt:Localize Value="{Binding Status}"><sgt:Localize.Converter><StaticResource ResourceKey="StatusToText" /></sgt:Localize.Converter></sgt:Localize></TextBlock.Text></TextBlock>""")]
    [Arguments("""<TextBlock Text="{Binding Source={sgt:Localize Value=Done, Converter={StaticResource StatusToText}}}" />""")]
    [Arguments("""<TextBlock><TextBlock.Styles><Style Selector="TextBlock"><Setter Property="Text" Value="{sgt:Localize Value={Binding Status}, Converter={StaticResource StatusToText}}" /></Style></TextBlock.Styles></TextBlock>""")]
    public void Run_When_TheXamlIsRight_Then_NothingIsReported(string body)
    {
        var result = AvaloniaGeneratorHarness.Run(new AvaloniaTestProject().AddControl("Main", body));

        result.GeneratorDiagnostics.Should().BeEmpty(AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    [Arguments("PublishAot")]
    [Arguments("IsAotCompatible")]
    public void Run_When_ReflectionBindingsAreUsedUnderNativeAot_Then_SGT3301WarnsForEachOne(string property)
    {
        var body = """
            <StackPanel>
                <TextBlock Text="{sgt:Localize '{}{Done} files', {ReflectionBinding Done}}" />
                <TextBlock Text="{sgt:Localize Value={ReflectionBinding State}}" />
                <TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={ReflectionBinding FileCount}}" />
                <TextBlock Text="{sgt:Localize '{}{Done} files', {CompiledBinding Done}}" />
            </StackPanel>
            """;

        var result = AvaloniaGeneratorHarness.Run(new AvaloniaTestProject().AsAot(property).AddControl("Main", body));

        result.Ids.Should().Equal(new[] { "SGT3301", "SGT3301", "SGT3301" }, AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Select(x => ExtensionsTest.Position(x).Line).Should().Equal(6, 7, 8);
        result.GeneratorDiagnostics[0].GetMessage().Should().Contain("{ReflectionBinding Done}");
    }

    [Test]
    public void Run_When_ReflectionBindingsAreUsedWithoutNativeAot_Then_NothingIsReported()
    {
        var project = new AvaloniaTestProject().AddControl("Main", """<TextBlock Text="{sgt:Localize '{}{Done} files', {ReflectionBinding Done}}" />""");
        project.Properties["PublishAot"] = "false";

        var result = AvaloniaGeneratorHarness.Run(project);

        result.GeneratorDiagnostics.Should().BeEmpty(AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
    }

    [Test]
    [Arguments("""{sgt:Plural 'One file', 'Many files'}""", "'One file'/'Many files'")]
    [Arguments("""{sgt:Plural '{}{Count} file', '{}{Count} files', {Binding Count}}""", "'{Count} file'/'{Count} files'")]
    [Arguments("""{sgt:Plural '{}{Done} of {Total} file', '{}{Done} of {Total} files', {Binding Done}, {Binding Total}}""", "'{Done} of {Total} file'/'{Done} of {Total} files'")]
    public void Run_When_APluralHasNoCount_Then_SGT3011SaysWhatToSet(string usage, string where)
    {
        var result = AvaloniaGeneratorHarness.Run(new AvaloniaTestProject().AddControl("Main", "<TextBlock Text=\"" + usage + "\" />"));

        result.Ids.Should().Equal(new[] { "SGT3011" }, AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().Severity.Should().Be(Microsoft.CodeAnalysis.DiagnosticSeverity.Error);
        result.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Be(where + " has no count; set Count={Binding ...}, Count=<argument name> or a number such as Count=2");
    }

    [Test]
    public void Run_When_TheCountIsNotAWholeNumber_Then_SGT3011SaysItIsNeitherANameNorAWholeNumber()
    {
        var result = AvaloniaGeneratorHarness.Run(new AvaloniaTestProject().AddControl("Main", """<TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count=2.5}" />"""));

        result.Ids.Should().Equal(new[] { "SGT3011" }, AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().EndWith("has Count='2.5', which is neither an argument name nor a whole number");
    }

    [Test]
    public void Run_When_ABoundCountIsOnATranslationSource_Then_SGT3016SaysItShowsNothingOrItsNullText()
    {
        var result = AvaloniaGeneratorHarness.Run(new AvaloniaTestProject().AddControl("Main", """<TextBlock Text="{Binding Source={sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, NullText='No files yet'}}" />"""));

        result.Ids.Should().Equal(new[] { "SGT3016" }, AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain("is not bound, because the Source of a binding keeps no bindings of its own, so it shows nothing, or its NullText;");
    }

    [Test]
    public void Run_When_TheConverterParameterIsABinding_Then_SGT3022SaysItIsNotBound()
    {
        var result = AvaloniaGeneratorHarness.Run(new AvaloniaTestProject().AddControl("Main", """<TextBlock Text="{sgt:Localize Value={Binding Status}, Converter={StaticResource StatusToText}, ConverterParameter={Binding Mode}}" />"""));

        result.Ids.Should().Equal(new[] { "SGT3022" }, AvaloniaHarnessResult.Describe(result.GeneratorDiagnostics));
        result.GeneratorDiagnostics.Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain("is a binding, which is not bound here;");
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

        var result = AvaloniaGeneratorHarness.Run(new AvaloniaTestProject().AddControl("Main", body));

        result.Ids.Should().Equal("SGT3002", "SGT3011");
        result.GeneratorDiagnostics.Select(x => ExtensionsTest.Position(x).Line).Should().Equal(6, 7);
    }
}
