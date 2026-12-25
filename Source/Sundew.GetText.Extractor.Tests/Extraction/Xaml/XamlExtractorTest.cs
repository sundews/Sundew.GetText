// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlExtractorTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Extraction.Xaml;

using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Extraction;
using Sundew.GetText.Extractor.Extraction.Xaml;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// sgx reads <c>{sgt:Localize}</c> and <c>{sgt:Plural}</c> from WPF, Avalonia and WinUI XAML with the generators' scanners.
/// Keys are written <c>domain|context|msgid|plural</c>, <c>~</c> for none.
/// </summary>
public class XamlExtractorTest
{
    private const string WpfRoot = """<UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:sgt="http://sundew.dev/gettext" xmlns:l="clr-namespace:My.Library;assembly=My.Library">""";
    private const string WpfEnd = "</UserControl>";
    private const string AvaloniaRoot = """<UserControl xmlns="https://github.com/avaloniaui" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:sgt="http://sundew.dev/gettext" xmlns:l="using:My.Library">""";
    private const string AvaloniaEnd = "</UserControl>";
    private const string WinUIRoot = """<UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:sgt="using:Sundew.GetText" xmlns:l="using:My.Library">""";
    private const string WinUIEnd = "</UserControl>";

    public static System.Collections.Generic.IEnumerable<string> Platforms()
    {
        yield return nameof(XamlPlatformKind.Wpf);
        yield return nameof(XamlPlatformKind.Avalonia);
        yield return nameof(XamlPlatformKind.WinUI);
    }

    [Test]
    [MethodDataSource(nameof(Platforms))]
    public void Extract_When_LocalizeForms_Then_EachGivesItsKey(string platform)
    {
        var result = Extract(platform, """
              <StackPanel>
                <TextBlock Text="{sgt:Localize 'Open file'}" />
                <TextBlock Text="{sgt:Localize Text='Close', Context=Menu}" />
                <TextBlock Text="{sgt:Localize Saved}" />
                <TextBlock Text="{sgt:Localize 'Price: {Price:N2} each', Argument0={Binding Price}}" />
                <TextBlock Text="{sgt:Localize 'Balance: {0:N2}', Argument0={Binding Balance}}" />
                <TextBlock Text="{sgt:Localize Text='Other', Domain=Shared}" />
                <TextBlock Text="{sgt:Plural Text='One file', PluralText='{}{Count} files', Count=Count}" />
                <TextBlock>
                  <TextBlock.Text>
                    <sgt:Localize Text="Element form" />
                  </TextBlock.Text>
                </TextBlock>
              </StackPanel>
            """);

        result.Keys.Should().Equal(
            "~|~|Open file|~",
            "~|Menu|Close|~",
            "~|~|Saved|~",
            "~|~|Price: {Price} each|~",
            "~|~|Balance: {0:N2}|~",
            "Shared|~|Other|~",
            "~|~|One file|{Count} files",
            "~|~|Element form|~");
        result.Texts.Select(x => x.IsFormatted).Should().Equal(false, false, false, true, true, false, true, false);
    }

    [Test]
    [MethodDataSource(nameof(Platforms))]
    public void Extract_When_ATextHasFormats_Then_TheOnesTheMsgidDoesNotShowAreKept(string platform)
    {
        var result = Extract(platform, """
              <StackPanel>
                <TextBlock Text="{sgt:Localize 'Price: {Price,12:N2} each, {Total}', Argument0={Binding Price}, Argument1={Binding Total}}" />
                <TextBlock Text="{sgt:Localize 'Balance: {0:N2}', Argument0={Binding Balance}}" />
                <TextBlock Text="{sgt:Plural Text='One file ({Size:N1} MB)', PluralText='{}{Count:N0} files ({Size:N2} MB)', Count=Count}" />
              </StackPanel>
            """);

        result.Texts.Select(x => string.Join(" ", x.Formats.Select(y => y.Key + y.Value))).Should().Equal("Price:N2 Total", string.Empty, "Count:N0 Size:N2");
    }

    [Test]
    [Arguments("http://sundew.dev/gettext", true)]
    [Arguments("https://sundew.dev/gettext", false)]
    [Arguments("http://sundew.dev/gettext/", false)]
    [Arguments("http://sundew.dev/GetText", false)]
    public void Extract_When_TheXmlNamespaceIsWritten_Then_OnlyTheExactOneIsSundewGetText(string xmlNamespace, bool isExtracted)
    {
        foreach (var (platform, root) in new[] { (XamlPlatformKind.Wpf, WpfRoot), (XamlPlatformKind.Avalonia, AvaloniaRoot) })
        {
            var xaml = root.Replace("xmlns:sgt=\"http://sundew.dev/gettext\"", "xmlns:sgt=\"" + xmlNamespace + "\"") + """<TextBlock Text="{sgt:Localize 'Open file'}" /></UserControl>""";

            var result = ExtractionHarness.ExtractXaml(xaml, platform);

            result.Keys.Should().Equal(isExtracted ? ["~|~|Open file|~"] : []);
        }
    }

    [Test]
    [MethodDataSource(nameof(Platforms))]
    public void Extract_When_LibraryExtension_Then_TheDomainOfTheProjectWithThatNamespaceIsUsed(string platform)
    {
        var result = Extract(platform, """<TextBlock Text="{l:Localize 'From the library'}" />""", x => x == "My.Library" ? "Library" : null);

        result.Keys.Should().Equal("Library|~|From the library|~");
    }

    [Test]
    [MethodDataSource(nameof(Platforms))]
    public void Extract_When_LibraryOfTheExtensionIsNoInputProject_Then_ItIsSkippedAndReported(string platform)
    {
        var result = Extract(platform, """<TextBlock Text="{l:Localize 'From a package'}" />""", _ => string.Empty);

        result.Keys.Should().BeEmpty();
        result.DiagnosticIds.Should().Equal(SgxDiagnostics.UnknownLibrary);
    }

    [Test]
    [MethodDataSource(nameof(Platforms))]
    public void Extract_When_TextHasHolesButNoArguments_Then_ItIsFormattedAsAtRunTimeAndReported(string platform)
    {
        var result = Extract(platform, """<TextBlock Text="{sgt:Localize 'Plain {0} no args'}" />""");

        result.Keys.Should().Equal("~|~|Plain {0} no args|~");
        result.Texts.Single().IsFormatted.Should().BeTrue();
        result.DiagnosticIds.Should().Equal(SgxDiagnostics.HolesWithoutArguments);
    }

    [Test]
    [Arguments("Wpf", "'Plain {0} no args' has holes but no arguments or Value; the run time formats it anyway, so a hole without a value shows empty", "'{Done} of {Total} files' has holes but no arguments or Value; the run time formats it anyway, so a hole without a value shows raw, as {Done}")]
    [Arguments("Avalonia", "'Plain {0} no args' has holes but no arguments or Value; the run time formats it anyway, so a hole without a value shows empty", "'{Done} of {Total} files' has holes but no arguments or Value; the run time formats it anyway, so a hole without a value shows raw, as {Done}")]
    [Arguments("WinUI", "'Plain {0} no args' has holes but its element sets no sgt:Localizations arguments or Value; the run time formats it anyway, so a hole without a value shows empty", "'{Done} of {Total} files' has holes but its element sets no sgt:Localizations arguments or Value; the run time formats it anyway, so a hole without a value shows raw, as {Done}")]
    public void Extract_When_TextHasHolesButNoArguments_Then_SGX0018SaysWhatTheRunTimeShows(string platform, string numbered, string named)
    {
        var result = Extract(platform, """
              <StackPanel>
                <TextBlock Text="{sgt:Localize 'Plain {0} no args'}" />
                <TextBlock Text="{sgt:Localize '{}{Done} of {Total} files'}" />
                <TextBlock Text="{sgt:Localize '{}{0} of {Total}'}" />
              </StackPanel>
            """);

        result.Texts.Select(x => x.IsFormatted).Should().Equal(true, true, true);
        result.Diagnostics.Select(x => x.Message).Should().Equal(
            numbered,
            named,
            numbered.Replace("'Plain {0} no args'", "'{0} of {Total}'", System.StringComparison.Ordinal).Replace("a hole without a value shows empty", "a numbered hole without a value shows empty and a named one shows raw", System.StringComparison.Ordinal));
    }

    [Test]
    [MethodDataSource(nameof(Platforms))]
    public void Extract_When_ANumberedHoleIs10OrMore_Then_SGX0018SaysItShowsRaw(string platform)
    {
        // The run time has slots for {0} to {9} only (ArgumentInput.ArgumentCount), so {10} without a value shows raw on every platform.
        var result = Extract(platform, """
              <StackPanel>
                <TextBlock Text="{sgt:Localize 'Item {10} and {0}'}" />
                <TextBlock Text="{sgt:Localize 'Only {12}'}" />
                <TextBlock Text="{sgt:Localize 'Padded {00}'}" />
              </StackPanel>
            """);

        result.Texts.Select(x => x.IsFormatted).Should().Equal(true, true, true);
        result.Diagnostics.Select(x => x.Message.Substring(x.Message.IndexOf(", so ", System.StringComparison.Ordinal) + 5)).Should().Equal(
            "a hole from {0} to {9} without a value shows empty and any other shows raw, as {10}",
            "a hole without a value shows raw, as {12}",
            "a hole without a value shows empty");
    }

    [Test]
    public void Extract_When_AWinUISetterTextHasHoles_Then_OnlyNamedHolesAreReportedAndBothAreFormatted()
    {
        var result = Extract(nameof(XamlPlatformKind.WinUI), """
              <StackPanel>
                <StackPanel.Resources>
                  <Style x:Key="Numbered" TargetType="TextBlock">
                    <Setter Property="Text" Value="{sgt:Localize Text='Signed in as {0}'}" />
                  </Style>
                  <Style x:Key="Named" TargetType="TextBlock">
                    <Setter Property="Text" Value="{sgt:Localize Text='\{Done} of {Total} files'}" />
                  </Style>
                </StackPanel.Resources>
              </StackPanel>
            """);

        result.Keys.Should().Equal("~|~|Signed in as {0}|~", "~|~|{Done} of {Total} files|~");
        result.Texts.Select(x => x.IsFormatted).Should().Equal(true, true);
        result.Diagnostics.Select(x => x.Message).Should().Equal(
            "'{Done} of {Total} files' is in a Setter, whose text takes the values of each element the style applies to: named holes are filled only by an <sgt:Arg Placeholder=\"...\"> on those elements; the run time formats it, so a hole without a value shows raw, as {Done}");
    }

    [Test]
    [MethodDataSource(nameof(Platforms))]
    public void Extract_When_APluralHasANullText_Then_ItIsAPlainEntryInThePluralsDomainAndContext(string platform)
    {
        var bindCount = platform == nameof(XamlPlatformKind.WinUI) ? string.Empty : ", Count={Binding FileCount}";
        var result = Extract(platform, $$"""
              <StackPanel>
                <!-- TRANSLATORS: The file count. -->
                <TextBlock Text="{sgt:Plural Text='One file', PluralText='{}{FileCount} files', NullText='No files yet'{{bindCount}}}" />
                <TextBlock Text="{sgt:Plural Text='One file', PluralText='Many files', NullText='Not counted {yet}', Context=Disk, Domain=Shared{{bindCount}}}" />
                <TextBlock Text="{sgt:Plural Text='One disk', PluralText='Many disks', NullText=''{{bindCount}}}" />
                <TextBlock>
                  <TextBlock.Text>
                    <sgt:Plural Text="One item" PluralText="Many items" NullText="No items" />
                  </TextBlock.Text>
                </TextBlock>
              </StackPanel>
            """);

        result.Keys.Should().Equal(
            "~|~|One file|{FileCount} files",
            "~|~|No files yet|~",
            "Shared|Disk|One file|Many files",
            "Shared|Disk|Not counted {yet}|~",
            "~|~|One disk|Many disks",
            "~|~|One item|Many items",
            "~|~|No items|~");
        result.Texts.Select(x => x.IsFormatted).Should().Equal(true, false, true, false, true, true, false);
        result.Texts[1].Comments.Should().Equal(result.Texts[0].Comments);
        result.Texts[1].Line.Should().Be(result.Texts[0].Line);
        result.DiagnosticIds.Should().Equal(SgxDiagnostics.NullTextBraces);
    }

    [Test]
    [MethodDataSource(nameof(Platforms))]
    public void Extract_When_ANullTextHasBraces_Then_Sgx0020SaysItShowsAsWrittenAndItIsStillExtracted(string platform)
    {
        var bindCount = platform == nameof(XamlPlatformKind.WinUI) ? string.Empty : ", Count={Binding FileCount}";
        var escape = platform == nameof(XamlPlatformKind.WinUI) ? string.Empty : "{}";
        var result = Extract(platform, $$"""<TextBlock Text="{sgt:Plural Text='One file', PluralText='Many files', NullText='{{escape}}{0} files yet', Context=Disk{{bindCount}}}" />""");

        result.Keys.Should().Equal("~|Disk|One file|Many files", "~|Disk|{0} files yet|~");
        result.Diagnostics.Single().Id.Should().Be(SgxDiagnostics.NullTextBraces);
        result.Diagnostics.Single().Message.Should().Be("NullText '{0} files yet' of 'One file'/'Many files' (Context 'Disk') has braces, which it shows as written: a NullText is a plain text, translated but never formatted, because there is no count to show");
    }

    [Test]
    [MethodDataSource(nameof(Platforms))]
    public void Extract_When_ALibrarysPluralHasANullText_Then_ItIsInTheLibrarysDomain(string platform)
    {
        // A library's own {l:Plural} looks its texts up in the library's domain, its NullText too.
        var bindCount = platform == nameof(XamlPlatformKind.WinUI) ? string.Empty : ", Count={Binding FileCount}";
        var result = Extract(platform, $$"""<TextBlock Text="{l:Plural Text='One file', PluralText='Many files', NullText='No files yet', Context=Disk{{bindCount}}}" />""", x => x == "My.Library" ? "Library" : null);

        result.Keys.Should().Equal("Library|Disk|One file|Many files", "Library|Disk|No files yet|~");
        result.DiagnosticIds.Should().BeEmpty();
    }

    [Test]
    public void Extract_When_AWinUIBindingSourceHasAnEscapedQuotedText_Then_ItIsExtractedAsWinUIParsesIt()
    {
        // The escape, comma and braces in a quoted value of a nested extension belong to it (the WinUI tester's P11 usages).
        var result = Extract(nameof(XamlPlatformKind.WinUI), """
              <StackPanel>
                <TextBlock Text="{Binding Source={sgt:Plural Text='\{0} file, or more', PluralText='\{0} files', NullText='No count yet'}}" />
                <TextBlock Text="{Binding Source={sgt:Localize Text='\{Done} of {Total} files'}, Path=Text}" />
              </StackPanel>
            """);

        result.Keys.Should().Equal("~|~|{0} file, or more|{0} files", "~|~|No count yet|~", "~|~|{Done} of {Total} files|~");
    }

    [Test]
    [Arguments("Wpf")]
    [Arguments("Avalonia")]
    public void Extract_When_ABindingSourceHasAnEscapedUnquotedText_Then_ItIsATextAsTheXamlParserReadsIt(string platform)
    {
        // WPF's markup compiler and Avalonia's read \{0\} in a nested extension as the text {0} (probed); it is not a markup extension.
        var result = Extract(platform, """
              <TextBlock Text="{Binding Source={sgt:Plural Text=\{0\} file, PluralText=\{0\} files, Count={Binding FileCount}}}" />
            """);

        result.Keys.Should().Equal("~|~|{0} file|{0} files");
    }

    [Test]
    public void Extract_When_AnAvaloniaBindingSourceHasAnEscapedQuotedText_Then_ItIsExtractedAsAvaloniaParsesIt()
    {
        // Avalonia's XAML compiler keeps the escape, comma and braces of a quoted value in a nested extension for it (probed); WPF's markup
        // compiler rejects such a value (MC3043).
        var result = Extract("Avalonia", """
              <StackPanel>
                <TextBlock Text="{Binding Source={sgt:Plural Text='\{0} file, or more', PluralText='\{0} files', Count={Binding FileCount}, NullText='No count yet'}}" />
                <TextBlock Text="{Binding Source={sgt:Localize Text='a, {b}'}}" />
              </StackPanel>
            """);

        result.Keys.Should().Equal("~|~|{0} file, or more|{0} files", "~|~|No count yet|~", "~|~|a, {b}|~");
    }

    [Test]
    public void Extract_When_AWinUIBindingObjectElementHasATranslationSource_Then_ItIsExtracted()
    {
        var result = Extract(nameof(XamlPlatformKind.WinUI), """
              <StackPanel>
                <TextBlock sgt:Localizations.Argument0="{x:Bind ViewModel.UserName}"><TextBlock.Text><Binding Source="{sgt:Localize Text='Signed in as {0}'}" /></TextBlock.Text></TextBlock>
                <TextBlock><TextBlock.Text><Binding><Binding.Source><sgt:PluralExtension Text="One file" PluralText="Many files" NullText="No count yet" /></Binding.Source></Binding></TextBlock.Text></TextBlock>
              </StackPanel>
            """);

        result.Keys.Should().Equal("~|~|Signed in as {0}|~", "~|~|One file|Many files", "~|~|No count yet|~");
    }

    [Test]
    public void Extract_When_AWinUISetterHasAPluralWithANullText_Then_TheNullTextIsAnEntryInTheSettersDomainAndContext()
    {
        var result = Extract("WinUI", """
              <UserControl.Resources>
                <Style x:Key="FilesStyle" TargetType="TextBlock">
                  <!-- TRANSLATORS: Files on the disk. -->
                  <Setter Property="Text" Value="{sgt:Plural Text='One file', PluralText='Many files', NullText='No files yet', Context=Disk, Domain=Shared}" />
                </Style>
                <Style x:Key="OtherStyle" TargetType="TextBlock">
                  <Setter Property="Text" Value="{sgt:Plural Text='One file', PluralText='Many files', NullText='Nothing counted yet', Context=Disk, Domain=Shared}" />
                </Style>
              </UserControl.Resources>
            """);

        result.Keys.Should().Equal("Shared|Disk|One file|Many files", "Shared|Disk|No files yet|~", "Shared|Disk|One file|Many files", "Shared|Disk|Nothing counted yet|~");
        result.Texts[1].Comments.Should().Equal("TRANSLATORS: Files on the disk.");
        result.DiagnosticIds.Should().BeEmpty();
    }

    [Test]
    [Arguments("Avalonia")]
    [Arguments("WinUI")]
    public void Extract_When_ANullTextIsOnlyACarriageReturnOutsideWpf_Then_ItIsKeptAsWritten(string platform)
    {
        // Only WPF drops carriage returns; Avalonia keeps NullText='&#13;' (ProvideValueTest/CompiledXamlTest shows it at run time), and
        // the run time looks it up as written.
        var bindCount = platform == nameof(XamlPlatformKind.WinUI) ? string.Empty : ", Count={Binding N}";
        var result = Extract(platform, $$"""
              <StackPanel>
                <TextBlock Text="{sgt:Plural Text='One file', PluralText='Many files', NullText='&#13;'{{bindCount}}}" />
                <TextBlock Text="{sgt:Plural Text='One item', PluralText='Many items', NullText='No&#13;&#10;items'{{bindCount}}}" />
              </StackPanel>
            """);

        result.Keys.Should().Equal("~|~|One file|Many files", "~|~|\r|~", "~|~|One item|Many items", "~|~|No\r\nitems|~");
        result.DiagnosticIds.Should().BeEmpty();
    }

    [Test]
    public void Extract_When_AWpfTextHasCarriageReturns_Then_TheyAreDroppedAsWpfDoes()
    {
        var result = Extract("Wpf", """
              <StackPanel>
                <TextBlock Text="{sgt:Localize 'CRLF&#13;&#10;here'}" />
                <TextBlock Text="{sgt:Localize 'CR&#13;alone', Context='C&#13;&#10;D'}" />
                <TextBlock><TextBlock.Text><sgt:Localize Text="Element&#13;&#10;crlf" /></TextBlock.Text></TextBlock>
              </StackPanel>
            """);

        result.Keys.Should().Equal("~|~|CRLF\nhere|~", "~|C\nD|CRalone|~", "~|~|Element\ncrlf|~");
    }

    [Test]
    public void Extract_When_AWpfNullTextIsOnlyCarriageReturns_Then_ItIsNoEntry()
    {
        // WPF reads NullText='&#13;' as empty, which the run time treats as no NullText; an empty msgid would be the catalog's header.
        var result = Extract("Wpf", """
              <StackPanel>
                <TextBlock Text="{sgt:Plural 'One file', 'Many files', Count={Binding N}, NullText='&#13;'}" />
                <TextBlock><TextBlock.Text><sgt:Plural Text="One disk" PluralText="Many disks" Count="{Binding N}" NullText="&#13;&#13;" /></TextBlock.Text></TextBlock>
                <TextBlock Text="{sgt:Plural 'One item', 'Many items', Count={Binding N}, NullText='No&#13;&#10;items'}" />
              </StackPanel>
            """);

        result.Keys.Should().Equal("~|~|One file|Many files", "~|~|One disk|Many disks", "~|~|One item|Many items", "~|~|No\nitems|~");
        result.DiagnosticIds.Should().BeEmpty();
    }

    [Test]
    [MethodDataSource(nameof(Platforms))]
    public void Extract_When_ValueWithoutText_Then_NoEntryAndWithContextItIsReported(string platform)
    {
        var result = Extract(platform, """
              <StackPanel>
                <TextBlock Text="{sgt:Localize Value={Binding Status}}" />
                <TextBlock Text="{sgt:Localize Value={Binding Status}, Context=Short}" />
                <TextBlock Text="{sgt:Localize 'Status: {0}', Value={Binding Status}}" />
              </StackPanel>
            """);

        result.Keys.Should().Equal("~|~|Status: {0}|~");
        result.Texts.Single().IsFormatted.Should().BeTrue();
        result.DiagnosticIds.Should().Equal(SgxDiagnostics.EnumContext);
    }

    [Test]
    [Arguments(nameof(XamlPlatformKind.Wpf))]
    [Arguments(nameof(XamlPlatformKind.Avalonia))]
    public void Extract_When_AConverterMapsTheValue_Then_TheTextIsExtractedWithoutDiagnostics(string platform)
    {
        var result = Extract(platform, """
              <StackPanel>
                <TextBlock Text="{sgt:Localize Value={Binding Status}, Converter={StaticResource StatusToText}}" />
                <TextBlock Text="{sgt:Localize Value={Binding Status}, Converter={StaticResource StatusToText}, ConverterParameter=Short}" />
                <TextBlock Text="{sgt:Localize 'Status: {0}', Value={Binding Status}, Converter={StaticResource StatusToText}, ConverterParameter=Short}" />
                <TextBlock Text="{sgt:Plural '{}{0} file', '{}{0} files', Count={Binding FileCount}, Converter={StaticResource Count}}" />
                <TextBlock>
                  <TextBlock.Text>
                    <sgt:Localize Text="Total: {0}" Value="{Binding Balance}">
                      <sgt:Localize.Converter>
                        <StaticResource ResourceKey="CultureNumber" />
                      </sgt:Localize.Converter>
                    </sgt:Localize>
                  </TextBlock.Text>
                </TextBlock>
              </StackPanel>
            """);

        result.Keys.Should().Equal("~|~|Status: {0}|~", "~|~|{0} file|{0} files", "~|~|Total: {0}|~");
        result.Texts.Select(x => x.IsFormatted).Should().Equal(true, true, true);
        result.DiagnosticIds.Should().BeEmpty();
    }

    [Test]
    [Arguments("Wpf")]
    [Arguments("Avalonia")]
    public void Extract_When_ATextIsABindingOrAPluralHasAValue_Then_TheMessageSaysWhatToWrite(string platform)
    {
        var result = Extract(platform, """
              <StackPanel>
                <TextBlock Text="{sgt:Localize {Binding Caption}}" />
                <TextBlock Text="{sgt:Plural Value={Binding Files}}" />
              </StackPanel>
            """);

        result.Keys.Should().BeEmpty();
        result.Diagnostics.Select(x => x.Message).Should().Equal(
            "the markup extension cannot be read (Text is the source text and cannot be bound; write Value={Binding Caption} instead); it is skipped",
            "the markup extension cannot be read (a plural has no Value; write Count={Binding FileCount} for the number, or, for a finished plural from C#, use {Binding Files.Text} instead of {Plural}); it is skipped");
    }

    [Test]
    [Arguments("Wpf")]
    [Arguments("Avalonia")]
    public void Extract_When_ABindingStandsInsideAText_Then_TheTextIsSkippedAndTheMessageSaysWhatToWrite(string platform)
    {
        var result = Extract(platform, """<TextBlock Text="{sgt:Localize 'Hello {Binding UserName}'}" />""");

        result.Keys.Should().BeEmpty();
        result.Diagnostics.Select(x => x.Id + ": " + x.Message).Should().Equal(
            "SGX0008: the markup extension cannot be read ({Binding UserName} cannot stand inside a text; write 'Hello {UserName}' and add {Binding UserName} as an argument); it is skipped");
    }

    [Test]
    [Arguments("""{sgt:Localize Text={x:Bind ViewModel.Caption}}""", "the markup extension cannot be read (Text is the source text and cannot be bound; bind sgt:Localizations.Value on the element instead); it is skipped")]
    [Arguments("""{sgt:Localize {Binding Caption}}""", "the markup extension cannot be read (the text is the source text and cannot be bound; bind sgt:Localizations.Value on the element instead); it is skipped")]
    [Arguments("""{sgt:Plural Text={x:Bind ViewModel.Files, Mode=OneWay}}""", "the markup extension cannot be read (Text is the source text and cannot be bound; for a finished plural from C#, use {x:Bind ViewModel.Files.Text, Mode=OneWay} instead of {Plural}); it is skipped")]
    [Arguments("""{sgt:Localize Text={StaticResource Caption}}""", "the Text is given by another markup extension, so sgx cannot see it; nothing is extracted")]
    [Arguments("""{sgt:Localize Context=Menu}""", "the markup extension has no text and no Value; nothing is extracted")]
    public void Extract_When_AWinUITextIsNotWritten_Then_TheMessageSaysWhy(string usage, string message)
    {
        var result = Extract("WinUI", "<TextBlock Text=\"" + usage + "\" />");

        result.Keys.Should().BeEmpty();
        result.Diagnostics.Select(x => x.Id + ": " + x.Message).Should().Equal("SGX0008: " + message);
    }

    [Test]
    public void Extract_When_AWinUIConverterMapsTheValue_Then_TheTextIsExtractedWithoutDiagnostics()
    {
        var result = Extract(nameof(XamlPlatformKind.WinUI), """
              <StackPanel>
                <StackPanel.Resources>
                  <Style x:Key="Converted" TargetType="TextBlock">
                    <Setter Property="Text" Value="{sgt:Localize Converter={StaticResource StatusToText}}" />
                  </Style>
                </StackPanel.Resources>
                <TextBlock Text="{sgt:Localize Converter={StaticResource StatusToText}}" sgt:Localizations.Value="{Binding Status}" />
                <TextBlock Text="{sgt:Localize Converter={StaticResource StatusToText}, ConverterParameter=Short}" sgt:Localizations.Value="{Binding Status}" />
                <TextBlock Text="{sgt:Localize 'Status: {0}', Converter={StaticResource StatusToText}}" sgt:Localizations.Value="{Binding Status}" />
                <TextBlock Text="{sgt:Plural Text='One file', PluralText='Many files', Converter={StaticResource Count}}" sgt:Localizations.Count="{Binding FileCount}" />
              </StackPanel>
            """);

        result.Keys.Should().Equal("~|~|Status: {0}|~", "~|~|One file|Many files");
        result.DiagnosticIds.Should().BeEmpty();
    }

    [Test]
    [MethodDataSource(nameof(Platforms))]
    public void Extract_When_AConverterHasNoValue_Then_TheTextIsStillExtracted(string platform)
    {
        var result = Extract(platform, """<TextBlock Text="{sgt:Localize Open, Converter={StaticResource StatusToText}, ConverterParameter=Short}" />""");

        result.Keys.Should().Equal("~|~|Open|~");
        result.DiagnosticIds.Should().BeEmpty();
    }

    [Test]
    [MethodDataSource(nameof(Platforms))]
    public void Extract_When_TranslatorsComment_Then_ItIsTheTextsComment(string platform)
    {
        var result = Extract(platform, """
              <StackPanel>
                <!-- TRANSLATORS: Shown on the toolbar. -->
                <TextBlock Text="{sgt:Localize 'Open'}" />
                <!-- Not for translators. -->
                <TextBlock Text="{sgt:Localize 'Close'}" />
              </StackPanel>
            """);

        result.Texts.Select(x => string.Join("/", x.Comments)).Should().Equal("TRANSLATORS: Shown on the toolbar.", string.Empty);
    }

    [Test]
    public void Extract_When_WinUIAttachedValueAndArguments_Then_TheTextIsFormattedOrTheEnumContextIsReported()
    {
        var result = Extract(nameof(XamlPlatformKind.WinUI), """
              <StackPanel>
                <TextBlock Text="{sgt:Localize 'Status: {0}'}" sgt:Localizations.Value="{Binding Status}" />
                <TextBlock Text="{sgt:Localize Context=Short}" sgt:Localizations.Value="{Binding Status}" />
                <TextBlock Text="{sgt:Localize '{}{Done} of {Total}'}" sgt:Localizations.Argument0="{Binding Done}" sgt:Localizations.Argument1="{Binding Total}" />
              </StackPanel>
            """);

        result.Keys.Should().Equal("~|~|Status: {0}|~", "~|~|{Done} of {Total}|~");
        result.Texts.Select(x => x.IsFormatted).Should().Equal(true, true);
        result.DiagnosticIds.Should().Equal(SgxDiagnostics.EnumContext);
    }

    [Test]
    public void Extract_When_AWinUIValueIsAPropertyElement_Then_ItIsAValueAsAnAttributeIs()
    {
        var result = Extract(nameof(XamlPlatformKind.WinUI), """
              <StackPanel>
                <TextBlock Text="{sgt:Localize Converter={StaticResource StatusToText}}"><sgt:Localizations.Value><x:String>Ready</x:String></sgt:Localizations.Value></TextBlock>
                <TextBlock Text="{sgt:Localize 'Status: {0}'}"><sgt:Localizations.Value><x:String>Ready</x:String></sgt:Localizations.Value></TextBlock>
              </StackPanel>
            """);

        result.Keys.Should().Equal("~|~|Status: {0}|~");
        result.Texts.Select(x => x.IsFormatted).Should().Equal(true);
        result.DiagnosticIds.Should().BeEmpty();
    }

    [Test]
    public void Extract_When_FileDoesNotParse_Then_ItIsSkippedAndReported()
    {
        var result = ExtractionHarness.ExtractXaml("<UserControl><TextBlock></UserControl>", XamlPlatformKind.Wpf);

        result.Texts.Should().BeEmpty();
        result.DiagnosticIds.Should().Equal(SgxDiagnostics.InvalidXaml);
    }

    [Test]
    [MethodDataSource(nameof(Platforms))]
    public void Extract_When_UsageHasNoTextAndNoValue_Then_ItIsReported(string platform)
    {
        var result = Extract(platform, """<TextBlock Text="{sgt:Localize Context=Menu}" />""");

        result.Texts.Should().BeEmpty();
        result.DiagnosticIds.Should().Equal(SgxDiagnostics.InvalidUsage);
    }

    [Test]
    [Arguments("a.axaml", "", false, false, "Avalonia")]
    [Arguments("a.xaml", "", true, false, "Wpf")]
    [Arguments("a.xaml", "", false, true, "WinUI")]
    [Arguments("a.xaml", "xmlns=\"https://github.com/avaloniaui\"", false, false, "Avalonia")]
    [Arguments("a.xaml", "xmlns:l=\"using:X\"", false, false, "WinUI")]
    [Arguments("a.xaml", "xmlns:l=\"clr-namespace:X\"", false, false, "Wpf")]
    public void GetPlatform_When_FileAndProject_Then_TheScannerIsChosen(string path, string text, bool useWpf, bool useWinUI, string expected)
    {
        XamlExtractor.GetPlatform(path, text, useWpf, useWinUI).ToString().Should().Be(expected);
    }

    private static ExtractionResult Extract(string platformName, string body, System.Func<string, string?>? getNamespaceDomain = null)
    {
        var platform = System.Enum.Parse<XamlPlatformKind>(platformName);
        var (root, end) = platform switch
        {
            XamlPlatformKind.Avalonia => (AvaloniaRoot, AvaloniaEnd),
            XamlPlatformKind.WinUI => (WinUIRoot, WinUIEnd),
            _ => (WpfRoot, WpfEnd),
        };
        return ExtractionHarness.ExtractXaml(root + "\n" + body + "\n" + end, platform, getNamespaceDomain);
    }
}
