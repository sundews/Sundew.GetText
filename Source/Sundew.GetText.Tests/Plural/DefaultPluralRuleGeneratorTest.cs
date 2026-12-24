// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DefaultPluralRuleGeneratorTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Plural;

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Sundew.GetText.Plural;
using AwesomeAssertions;
using TUnit.Core;

[NotInParallel("ProcessWideState")]
public class DefaultPluralRuleGeneratorTest
    {
        [Test]
        public void TestDefaultForms()
        {
            var dict = new Dictionary<string, Dictionary<long, int>>()
                {
                    {
                        "en-US", new Dictionary<long, int>()
                        {
                            { 0, 1 },
                            { 1, 0 },
                            { 2, 1 },
                            { 3, 1 },
                            { 5, 1 },
                            { 10, 1 },
                            { 999, 1 },
                        }
                    },
                    {
                        "ja-JP", new Dictionary<long, int>()
                        {
                            { 0, 0 },
                            { 1, 0 },
                            { 2, 0 },
                            { 3, 0 },
                            { 5, 0 },
                            { 10, 0 },
                            { 999, 0 },
                        }
                    },
                    {
                        "fa-IR", new Dictionary<long, int>()
                        {
                            { 0, 0 },
                            { 1, 0 },
                            { 2, 1 },
                            { 3, 1 },
                            { 5, 1 },
                            { 10, 1 },
                            { 999, 1 },
                        }
                    },
                    {
                        "ar-SA", new Dictionary<long, int>()
                        {
                            { 0, 0 },
                            { 1, 1 },
                            { 2, 2 },
                            { 3, 3 },
                            { 5, 3 },
                            { 10, 3 },
                            { 99, 4 },
                            { 100, 5 },
                            { 103, 3 },
                            { 999, 4 },
                        }
                    },
                    {
                        "hi", new Dictionary<long, int>()
                        {
                            { 0, 0 },
                            { 1, 0 },
                            { 2, 1 },
                            { 3, 1 },
                            { 5, 1 },
                            { 10, 1 },
                            { 999, 1 },
                        }
                    },
                    {
                        "fr", new Dictionary<long, int>()
                        {
                            { 0, 0 },
                            { 1, 0 },
                            { 2, 1 },
                            { 3, 1 },
                            { 5, 1 },
                            { 10, 1 },
                            { 999, 1 },
                        }
                    },
                    {
                        "lv", new Dictionary<long, int>()
                        {
                            { 0, 2 },
                            { 1, 0 },
                            { 2, 1 },
                            { 3, 1 },
                            { 5, 1 },
                            { 10, 1 },
                            { 11, 1 },
                            { 21, 0 },
                            { 999, 1 },
                        }
                    },
                    {
                        "se", new Dictionary<long, int>()
                        {
                            { 0, 2 },
                            { 1, 0 },
                            { 2, 1 },
                            { 3, 2 },
                            { 5, 2 },
                            { 10, 2 },
                            { 999, 2 },
                        }
                    },
                    {
                        "ru-RU", new Dictionary<long, int>()
                        {
                            { 0, 2 },
                            { 1, 0 },
                            { 2, 1 },
                            { 3, 1 },
                            { 5, 2 },
                            { 10, 2 },
                            { 999, 2 },
                        }
                    },
                };

            var generator = new DefaultPluralRuleGenerator();
            foreach (var testCase in dict)
            {
                var locale = new CultureInfo(testCase.Key);
                var rule = generator.CreateRule(locale);
                foreach (var data in testCase.Value)
                {
                    rule.Evaluate(data.Key).Should().Be(data.Value);
                }
            }
        }

        [Test]
        [Arguments("ar", "nplurals=6; plural=n==0 ? 0 : n==1 ? 1 : n==2 ? 2 : n%100>=3 && n%100<=10 ? 3 : n%100>=11 ? 4 : 5;")]
        [Arguments("cy", "nplurals=4; plural=(n==1) ? 0 : (n==2) ? 1 : (n != 8 && n != 11) ? 2 : 3;")]
        [Arguments("is", "nplurals=2; plural=n%10!=1 || n%100==11;")]
        [Arguments("lv", "nplurals=3; plural=n%10==1 && n%100!=11 ? 0 : n != 0 ? 1 : 2;")]
        public void CreateRule_When_CatalogsOfTheLanguageCommonlyHaveAHeader_Then_TheRuleHasTheFormsOfThatHeader(string language, string header)
        {
            // msgstr[0] of a Latvian catalog is the form of 1, not of 0: a rule with another order shows the wrong forms of a catalog without the header.
            var expected = PluralForms.Parse(header).CreateRule();

            var rule = new DefaultPluralRuleGenerator().CreateRule(new CultureInfo(language));

            rule.NumPlurals.Should().Be(expected.NumPlurals);
            Enumerable.Range(0, 1000).Append(-1).Append(-22).Where(x => rule.Evaluate(x) != expected.Evaluate(x)).Should().BeEmpty();
        }
}