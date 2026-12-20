// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MoLoaderPluralFormsTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Loaders;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using AwesomeAssertions;
using Sundew.GetText.Loaders;
using Sundew.GetText.Plural;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// <see cref="MoLoader"/> applies the catalog's Plural-Forms header by default (NativeAOT section of the plan, design 6.5), with the data of <see cref="MoAstPluralLoaderTest"/>.
/// </summary>
public class MoLoaderPluralFormsTest
{
    private static readonly string LocalesDir = Path.Combine(AppContext.BaseDirectory, "TestResources", "locales");

    [Test]
    public void Load_When_TheCultureConflictsWithTheHeader_Then_TheHeaderDecidesThePluralForms()
    {
        using var stream = File.OpenRead(Path.Combine(LocalesDir, "ru_RU", "Test.mo"));
        var ignoredConflictingCulture = new CultureInfo("en-US");

        var catalog = new Catalog(new MoLoader(stream), ignoredConflictingCulture);

        foreach (object[] mapping in MoAstPluralLoaderTest.GetTestAstPluralRuleGeneratorData())
        {
            catalog.GetPluralString("{0} minute", "{0} minutes", (int)mapping[0], (int)mapping[0]).Should().Be((string)mapping[1]);
        }
    }

    [Test]
    public void Load_When_TheCatalogHasAHeader_Then_ThePluralRuleIsTheCachedRuleOfItsFormula()
    {
        string header;
        using (var stream = File.OpenRead(Path.Combine(LocalesDir, "ru_RU", "Test.mo")))
        {
            header = new MoFileParser().Parse(stream).Headers["Plural-Forms"];
        }

        using var catalogStream = File.OpenRead(Path.Combine(LocalesDir, "ru_RU", "Test.mo"));
        var catalog = new Catalog(new MoLoader(catalogStream), new CultureInfo("en-US"));

        catalog.PluralRule.Should().BeSameAs(PluralForms.Parse(header).CreateRule());
        catalog.PluralRule.NumPlurals.Should().Be(3);
        PluralRules.GetSource(PluralForms.Parse(header).Formula).Should().Be(ResolutionSource.BuiltIn);
    }

    [Test]
    public void Load_When_TheLoaderIsMoAstPluralLoader_Then_TheTreeInterpreterStillReadsTheHeader()
    {
        using var stream = File.OpenRead(Path.Combine(LocalesDir, "ru_RU", "Test.mo"));

        var catalog = new Catalog(new MoAstPluralLoader(stream), new CultureInfo("en-US"));

        catalog.PluralRule.Should().BeOfType<AstPluralRule>();
        catalog.GetPluralString("{0} minute", "{0} minutes", 22, 22).Should().Be("22 минуты");
    }

    [Test]
    [Arguments("ru-RU", 5L, "5 минут")]
    [Arguments("en-US", 5L, "5 минуты")]
    public void Load_When_TheCatalogHasNoHeader_Then_ThePluralRuleOfTheCultureIsUsed(string cultureName, long count, string expected)
    {
        var catalog = Load(null, new CultureInfo(cultureName));

        catalog.GetPluralString("{0} minute", "{0} minutes", count, count).Should().Be(expected);
    }

    [Test]
    [Arguments("nplurals=3; plural=n %% 10;")]
    [Arguments("nplurals=0; plural=n != 1;")]
    [Arguments("plural=n != 1;")]
    [Arguments("nplurals=3;")]
    public void Load_When_TheHeaderIsMalformed_Then_ThePluralRuleOfTheCultureIsUsedAndNothingThrows(string header)
    {
        var catalog = Load(header, new CultureInfo("ru-RU"));

        catalog.GetPluralString("{0} minute", "{0} minutes", 5, 5).Should().Be("5 минут");
        catalog.GetPluralString("{0} minute", "{0} minutes", 22, 22).Should().Be("22 минуты");
    }

    [Test]
    public void Load_When_TheHeaderFormulaIsNotBuiltIn_Then_ItIsCompiledAndUsed()
    {
        const string formula = "n%3==0 ? 0 : n%3==1 ? 1 : 2";

        var catalog = Load("nplurals=3; plural=" + formula + ";", new CultureInfo("en-US"));

        PluralRules.GetSource(formula).Should().Be(ResolutionSource.Compiled);
        catalog.GetPluralString("{0} minute", "{0} minutes", 3, 3).Should().Be("3 минута");
        catalog.GetPluralString("{0} minute", "{0} minutes", 4, 4).Should().Be("4 минуты");
        catalog.GetPluralString("{0} minute", "{0} minutes", 5, 5).Should().Be("5 минут");
    }

    [Test]
    public void Load_When_AGeneratorIsGiven_Then_ItIsOnlyTheFallbackForCatalogsWithoutAHeader()
    {
        var generator = new FixedPluralRuleGenerator(new PluralRule(3, _ => 2));

        var withHeader = Load("nplurals=3; plural=n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2;", new CultureInfo("ru-RU"), generator);
        var withoutHeader = Load(null, new CultureInfo("ru-RU"), generator);

        withHeader.GetPluralString("{0} minute", "{0} minutes", 1, 1).Should().Be("1 минута");
        withoutHeader.GetPluralString("{0} minute", "{0} minutes", 1, 1).Should().Be("1 минут");
    }

    private static Catalog Load(string? pluralForms, CultureInfo cultureInfo, IPluralRuleGenerator? generator = null)
    {
        var header = "Content-Type: text/plain; charset=UTF-8\n" + (pluralForms == null ? string.Empty : "Plural-Forms: " + pluralForms + "\n");
        var bytes = MoWriter.Write(header, new[] { new KeyValuePair<string, string[]>("{0} minute\0{0} minutes", new[] { "{0} минута", "{0} минуты", "{0} минут" }) });
        using var stream = new MemoryStream(bytes);
        return new Catalog(generator == null ? new MoLoader(stream) : new MoLoader(stream, generator), cultureInfo);
    }

    private sealed class FixedPluralRuleGenerator : IPluralRuleGenerator
    {
        private readonly IPluralRule rule;

        public FixedPluralRuleGenerator(IPluralRule rule)
        {
            this.rule = rule;
        }

        public IPluralRule CreateRule(CultureInfo cultureInfo) => this.rule;
    }
}
