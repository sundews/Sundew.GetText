// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogFileLoadingTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests;

using System.Globalization;
using System.IO;
using AwesomeAssertions;
using TUnit.Core;

[NotInParallel("ProcessWideState")]
public class CatalogFileLoadingTest
    {
        private readonly string localesDir;

        public CatalogFileLoadingTest()
        {
            this.localesDir = Path.Combine(Directory.GetCurrentDirectory(), Path.Combine("TestResources", "locales"));
        }

        [Test]
        public void TestEmpty()
        {
            var t = new Catalog();

            t.Translations.Should().BeEmpty();
            t.CultureInfo.Should().Be(CultureInfo.CurrentUICulture);

            t = new Catalog(new CultureInfo("fr"));
            t.CultureInfo.Should().Be(new CultureInfo("fr"));
        }

        [Test]
        public void TestStream()
        {
            using (var stream = File.OpenRead(Path.Combine(this.localesDir, Path.Combine("ru_RU", "Test.mo"))))
            {
                var t = new Catalog(stream, new CultureInfo("ru-RU"));
                TestLoadedTranslation(t);
            }
        }

        [Test]
        public void TestLocaleDir()
        {
            var t = new Catalog("Test", this.localesDir, new CultureInfo("ru-RU"));
            TestLoadedTranslation(t);
        }

        private static void TestLoadedTranslation(ICatalog t)
        {
            t.GetString("test").Should().Be("тест");
            t.GetString("test2").Should().Be("тест2");
            t.GetPluralString("{0} minute", "{0} minutes", 1, 1).Should().Be("1 минута");
            t.GetPluralString("{0} minute", "{0} minutes", 5, 5).Should().Be("5 минут");

            t.GetParticularString("context1", "test3").Should().Be("тест3контекст1");
            t.GetParticularString("context2", "test3").Should().Be("тест3контекст2");
        }
    }