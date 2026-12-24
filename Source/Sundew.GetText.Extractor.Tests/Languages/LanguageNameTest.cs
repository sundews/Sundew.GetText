// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LanguageNameTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Languages;

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.Extractor.Languages;
using Sundew.GetText.Extractor.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// The names of the languages of <c>sgx add</c>: .NET's for the files, gettext's for the <c>Language</c> header, and what is refused; with
/// and without the culture data of .NET (InvariantGlobalization).
/// </summary>
public class LanguageNameTest
{
    [Test]
    [Arguments("da", "da", "da")]
    [Arguments("pt-BR", "pt-BR", "pt_BR")]
    [Arguments("pt_BR", "pt-BR", "pt_BR")]
    [Arguments("PT-br", "pt-BR", "pt_BR")]
    [Arguments("es-419", "es-419", "es_419")]
    [Arguments("sr-latn", "sr-Latn", "sr@latin")]
    [Arguments("sr-Latn-RS", "sr-Latn-RS", "sr_RS@latin")]
    [Arguments("sr-Cyrl-RS", "sr-Cyrl-RS", "sr_RS")]
    [Arguments("uz-Cyrl", "uz-Cyrl", "uz@cyrillic")]
    [Arguments("zh-Hans", "zh-Hans", "zh_CN")]
    [Arguments("zh-Hant", "zh-Hant", "zh_TW")]
    [Arguments("zh-Hant-HK", "zh-Hant-HK", "zh_HK")]
    [Arguments("zh_CN", "zh-CN", "zh_CN")]
    [Arguments("nb", "nb", "nb")]
    [Arguments("jbo", "jbo", "jbo")]
    public void Parse_When_TheLanguageIsKnown_Then_BothSpellingsAreGiven(string text, string expectedName, string expectedGettextName)
    {
        foreach (var hasCultureData in new[] { true, false })
        {
            var name = LanguageName.Parse(text, hasCultureData);

            name.Name.Should().Be(expectedName);
            name.GettextName.Should().Be(expectedGettextName);
        }
    }

    [Test]
    public void Parse_When_ALanguageIsAccepted_Then_TheRunTimeListsItsCatalog()
    {
        using var folder = new TempFolder();
        var names = PluralFormsTable.Names.Where(x => !x.Contains('_')).Concat(CultureInfo.GetCultures(CultureTypes.AllCultures).Select(x => x.Name))
            .Select(TryParse).OfType<string>().Distinct().ToList();
        foreach (var name in names)
        {
            folder.Write("Locales/" + name + "/App.po", string.Empty);
        }

        var manager = new LocalizationManager(CultureInfo.GetCultureInfo("en"), new Dictionary<string, ICatalogSource> { ["App"] = new FolderCatalogSource(folder.GetPath("Locales")) });

        names.Should().HaveCountGreaterThan(200);
        manager.GetAvailableCultures("App").Select(x => x.Name).Should().BeEquivalentTo(names, x => x.Using<string>(y => y.Subject.Should().BeEquivalentTo(y.Expectation)).WhenTypeIs<string>());

        static string? TryParse(string text)
        {
            try
            {
                return LanguageName.Parse(text).Name;
            }
            catch (SgxInputException)
            {
                return null;
            }
        }
    }

    [Test]
    [Arguments("sr@latin", "sr-Latn")]
    [Arguments("sr_RS@latin", "sr-Latn-RS")]
    [Arguments("uz@cyrillic", "uz-Cyrl")]
    [Arguments("de_AT.UTF-8", "de-AT")]
    [Arguments("de_DE@euro", "de-DE")]
    [Arguments("iw", "he")]
    [Arguments("sh", "sr-Latn")]
    [Arguments("dk", "da")]
    [Arguments("zh-CHS", "zh-Hans")]
    [Arguments("zh_cht", "zh-Hant")]
    public void Parse_When_TheNameIsNotDotNets_Then_TheErrorSuggestsTheOneThatIs(string text, string expectedSuggestion)
    {
        foreach (var hasCultureData in new[] { true, false })
        {
            var act = () => LanguageName.Parse(text, hasCultureData);

            act.Should().Throw<SgxInputException>().Which.Message.Should().Be("'" + text + "' is not a language .NET knows. Did you mean " + expectedSuggestion + "?");
        }
    }

    [Test]
    [Arguments("xx")]
    [Arguments("xx-DK")]
    [Arguments("")]
    [Arguments("d")]
    [Arguments("@latin")]
    [Arguments("../da")]
    [Arguments("da/..")]
    public void Parse_When_TheLanguageIsUnknown_Then_TheErrorSaysHowToWriteOne(string text)
    {
        foreach (var hasCultureData in new[] { true, false })
        {
            var act = () => LanguageName.Parse(text, hasCultureData);

            act.Should().Throw<SgxInputException>().Which.Message.Should().EndWith("write its .NET name, such as da, pt-BR or sr-Latn.");
        }
    }

    [Test]
    [Arguments("da-DKK", "da")]
    [Arguments("da-Lat", "da")]
    [Arguments("da-1", "da")]
    [Arguments("da-12", "da")]
    [Arguments("da-DK-Latn", "da")]
    public void Parse_When_TheRestIsNoScriptRegionOrVariant_Then_TheErrorSuggestsTheLanguage(string text, string expectedSuggestion)
    {
        foreach (var hasCultureData in new[] { true, false })
        {
            var act = () => LanguageName.Parse(text, hasCultureData);

            act.Should().Throw<SgxInputException>().Which.Message.Should().EndWith("Did you mean " + expectedSuggestion + "?");
        }
    }

    [Test]
    [Arguments("ca-ES-valencia")]
    [Arguments("de-CH-1901")]
    [Arguments("sr-Latn-RS")]
    public void Parse_When_DotNetHasNoCultureData_Then_ScriptRegionAndVariantAreAccepted(string text)
    {
        LanguageName.Parse(text, false).Name.Should().Be(text);
    }

    [Test]
    [Arguments("da-ZZ", "da")]
    [Arguments("Danish", "da")]
    public void Parse_When_DotNetHasCultureData_Then_AWrongRegionAndAnEnglishNameAreRefusedWithASuggestion(string text, string expectedSuggestion)
    {
        var act = () => LanguageName.Parse(text);

        act.Should().Throw<SgxInputException>().Which.Message.Should().EndWith("Did you mean " + expectedSuggestion + "?");
    }
}
