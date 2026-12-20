// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RunTimeNamedFormatTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System.Collections.Generic;
using System.Globalization;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Named msgids known only at run time, as XAML writes them (<c>{Done} of {Total} files</c>): <see cref="LocalizationManager.GetArgumentNames"/>
/// and the named semantics of <see cref="LocalizationManager.GetFormattedString"/> and <see cref="LocalizationManager.GetFormattedPluralString"/>,
/// cross-checked against the C# shorthand for the same texts.
/// </summary>
public class RunTimeNamedFormatTest
{
    private const string Header = "Content-Type: text/plain; charset=UTF-8\nPlural-Forms: nplurals=2; plural=(n != 1);\n";

    [Test]
    [Arguments("{Done} of {Total} files", null, new[] { "Done", "Total" })]
    [Arguments("{Done} of {Total} file", "{Done} of {Total} files", new[] { "Done", "Total" })]
    [Arguments("One file", "{Count} files in {Folder}", new[] { "Count", "Folder" })]
    [Arguments("{Folder}: {Count} file", "{Count} files", new[] { "Count", "Folder" })]
    [Arguments("{Name} costs {Price:N2}", null, new[] { "Name", "Price" })]
    [Arguments("{1} of {0}", null, new[] { "0", "1" })]
    [Arguments("{0} costs {1:N2}", null, new[] { "0", "1" })]
    [Arguments("No holes", null, new string[0])]
    [Arguments("Broken {Done", null, new string[0])]
    [Arguments("{Done} of {0}", null, new string[0])]
    public void GetArgumentNames_When_Called_Then_TheNamesAreInArgumentOrder(string text, string? pluralText, string[] expected)
    {
        LocalizationManager.GetArgumentNames(text, pluralText).Should().Equal(expected);
    }

    [Test]
    public void GetFormattedString_When_TheTranslationReordersTheNames_Then_TheArgumentsFollowTheNamesAsInCSharp()
    {
        var manager = CreateManager(Cultures.Danish, T("{Done} of {Total} files", "{Total} filer, {Done} færdige"));
        var done = 2;
        var total = 7;

        var formatted = manager.GetFormattedString(Texts.Domain, null, "{Done} of {Total} files", new object?[] { 2, 7 });

        formatted.Should().Be("7 filer, 2 færdige");
#pragma warning disable SA1312, IDE1006 // Capitalized locals give the C# shorthand the XAML text's names.
        var Done = done;
        var Total = total;
#pragma warning restore SA1312, IDE1006
        Texts.For(manager).L($"{Done} of {Total} files").Value.Should().Be(formatted);
    }

    [Test]
    public void GetFormattedString_When_TheTranslationHasAnUnknownName_Then_TheMsgidIsFormatted()
    {
        var manager = CreateManager(Cultures.Danish, T("{Done} left", "{done} tilbage"));

        manager.GetFormattedString(Texts.Domain, null, "{Done} left", new object?[] { 3 }).Should().Be("3 left");
    }

    [Test]
    public void GetFormattedString_When_TheTranslationIsNumbered_Then_ItIsUsedAsIndexed()
    {
        var manager = CreateManager(Cultures.Danish, T("{Done} of {Total} files", "{1} filer, {0} færdige"));

        manager.GetFormattedString(Texts.Domain, null, "{Done} of {Total} files", new object?[] { 2, 7 }).Should().Be("7 filer, 2 færdige");
    }

    [Test]
    public void GetFormattedString_When_TheMsgidHasAFormat_Then_ItIsLookedUpWithoutItAndItAppliesToTheTranslation()
    {
        var manager = CreateManager(Cultures.Danish, T("{Name} costs {Price}", "{Price:.2f} kr. for {Name}"));

        var formatted = manager.GetFormattedString(Texts.Domain, null, "{Name} costs {Price:N2}", new object?[] { "Te", 1234.5 });

        formatted.Should().Be("1.234,50 kr. for Te");
#pragma warning disable SA1312, IDE1006 // Capitalized locals give the C# shorthand the XAML text's names.
        var Name = "Te";
        var Price = 1234.5;
#pragma warning restore SA1312, IDE1006
        Texts.For(manager).L($"{Name} costs {Price:N2}").Value.Should().Be(formatted);
    }

    [Test]
    public void GetFormattedString_When_TheMsgidHasAnAlignment_Then_ItIsLookedUpWithoutIt()
    {
        var manager = CreateManager(Cultures.Danish, T("[{Name}] of {Total} items", "{Total} ting, [{Name}]"));

        manager.GetFormattedString(Texts.Domain, null, "[{Name,4}] of {Total:N0} items", new object?[] { "a", 1234 }).Should().Be("1.234 ting, [   a]");
    }

    [Test]
    public void GetFormattedString_When_OnlyTheCatalogKeepsTheFormat_Then_TheEntryIsNotUsed()
    {
        // Rule 2 of the named placeholders: format specs and alignment stay in code, so a msgid never has them.
        var manager = CreateManager(Cultures.Danish, T("{Price:N2} each", "{Price} pr. stk."));

        manager.GetFormattedString(Texts.Domain, null, "{Price:N2} each", new object?[] { 2.5 }).Should().Be("2,50 each");
    }

    [Test]
    public void GetFormattedPluralString_When_TheMsgidHasAFormat_Then_ItIsLookedUpWithoutIt()
    {
        var manager = CreateManager(Cultures.Danish, P("{Count} file in {Size} MB", "{Count} files in {Size} MB", "{Count} fil på {Size} MB", "{Count} filer på {Size} MB"));

        manager.GetFormattedPluralString(Texts.Domain, null, "{Count} file in {Size:N1} MB", "{Count:N0} files in {Size:N1} MB", 1200, new object?[] { 1200, 2.75 })
            .Should().Be("1.200 filer på 2,8 MB");
    }

    [Test]
    public void GetFormattedString_When_ANumberedTranslationCannotBeFormatted_Then_TheMsgidIsFormattedAndItIsTracedOnce()
    {
        var manager = CreateManager(Cultures.Danish, T("Value {0} (bad index)", "Værdi {1}"), T("Value {0} (bad alignment)", "Wert {0,abc}"));
        using var trace = new TraceRecorder("(bad ");

        for (var i = 0; i < 5; i++)
        {
            manager.GetFormattedString(Texts.Domain, null, "Value {0} (bad index)", new object?[] { 1234.5 }).Should().Be("Value 1234,5 (bad index)");
            manager.GetFormattedString(Texts.Domain, null, "Value {0} (bad alignment)", new object?[] { 1234.5 }).Should().Be("Value 1234,5 (bad alignment)");
        }

        trace.Messages.Should().HaveCount(2);
    }

    [Test]
    public void GetFormattedString_When_TheLanguageSwitchesBetweenRejectedTranslations_Then_EachIsTracedOnce()
    {
        var source = new DictionaryCatalogSource()
            .Add("da", "Item {Name} (switching)", "Element {Name")
            .Add("de", "Item {Name} (switching)", "Element {Nam}")
            .Add("fr", "Item {Name} (switching)", "Élément {Name}}")
            .Add("ru", "Item {Name} (switching)", "Элемент {Name} {Other}");
        var manager = new LocalizationManager(Cultures.Danish, new Dictionary<string, ICatalogSource> { [Texts.Domain] = source });
        var cultures = new[] { Cultures.Danish, Cultures.German, Cultures.French, Cultures.Russian };
        using var trace = new TraceRecorder("(switching)");
#pragma warning disable SA1312, IDE1006 // A capitalized local gives the C# shorthand the XAML text's name.
        var Name = "Bob";
#pragma warning restore SA1312, IDE1006

        for (var i = 0; i < 40; i++)
        {
            manager.Culture = cultures[i % cultures.Length];
            manager.GetFormattedString(Texts.Domain, null, "Item {Name} (switching)", new object?[] { Name }).Should().Be("Item Bob (switching)");
            Texts.For(manager).L($"Item {Name} (switching)").Value.Should().Be("Item Bob (switching)");
        }

        trace.Messages.Should().HaveCount(8);
    }

    [Test]
    public void GetFormattedString_When_ThereIsNoTranslation_Then_TheMsgidIsFormattedByName()
    {
        var manager = CreateManager(Cultures.Danish);

        manager.GetFormattedString(Texts.Domain, null, "{Name} costs {Price:N2}", new object?[] { "Te", 1234.5 }).Should().Be("Te costs 1.234,50");
        manager.GetFormattedString(Texts.Domain, null, "{Done} of {Total} files", new object?[] { 2, "{Total}" }).Should().Be("2 of {Total} files");
    }

    [Test]
    public void GetFormattedString_When_TheMsgidIsNumbered_Then_TheTranslationIsUsedAsWritten()
    {
        var manager = CreateManager(Cultures.Danish, T("{0} costs {1:N2}", "{0} koster {1:N2}"));

        manager.GetFormattedString(Texts.Domain, null, "{0} costs {1:N2}", new object?[] { "Te", 1234.5 }).Should().Be("Te koster 1.234,50");
    }

    [Test]
    public void GetFormattedPluralString_When_TheMsgidIsNamed_Then_TheFormFollowsTheCountAndTheArgumentsTheNames()
    {
        var manager = CreateManager(
            Cultures.Danish,
            P("{Done} of {Total} file", "{Done} of {Total} files", "{Total} fil, {Done} færdig", "{Total} filer, {Done} færdige"));

        manager.GetFormattedPluralString(Texts.Domain, null, "{Done} of {Total} file", "{Done} of {Total} files", 1, new object?[] { 1, 1 }).Should().Be("1 fil, 1 færdig");
        manager.GetFormattedPluralString(Texts.Domain, null, "{Done} of {Total} file", "{Done} of {Total} files", 5, new object?[] { 2, 5 }).Should().Be("5 filer, 2 færdige");
    }

    [Test]
    public void GetFormattedPluralString_When_TheSingularHasOnlySomeNames_Then_ThePluralsNamesComeFirst()
    {
        var manager = CreateManager(Cultures.Danish);
        var names = LocalizationManager.GetArgumentNames("One file in {Folder}", "{Count} files in {Folder}");

        names.Should().Equal("Count", "Folder");
        manager.GetFormattedPluralString(Texts.Domain, null, "One file in {Folder}", "{Count} files in {Folder}", 1, new object?[] { 1, "C:" }).Should().Be("One file in C:");
        manager.GetFormattedPluralString(Texts.Domain, null, "One file in {Folder}", "{Count} files in {Folder}", 3, new object?[] { 3, "C:" }).Should().Be("3 files in C:");
    }

    private static LocalizationManager CreateManager(CultureInfo culture, params KeyValuePair<string, string[]>[] entries)
    {
        var source = new MoBytesCatalogSource(culture.Name, MoWriter.Write(Header, entries));
        return new LocalizationManager(culture, new Dictionary<string, ICatalogSource> { [Texts.Domain] = source });
    }

    private static KeyValuePair<string, string[]> T(string text, string translation)
    {
        return new KeyValuePair<string, string[]>(text, new[] { translation });
    }

    private static KeyValuePair<string, string[]> P(string text, string pluralText, params string[] translations)
    {
        return new KeyValuePair<string, string[]>(text + "\0" + pluralText, translations);
    }
}
