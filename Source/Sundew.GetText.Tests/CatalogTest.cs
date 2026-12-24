// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests;

using System.Globalization;
using AwesomeAssertions;
using TUnit.Core;

[NotInParallel("ProcessWideState")]
public class CatalogTest
    {
        [Test]
        public void TestGetString()
        {
            var t = new Catalog();
            t.Translations.Add("key1", new[] { "value1" });
            t.Translations.Add("key2", new[] { "value2" });
            t.Translations.Add("key3", new[] { "value3plural1", "value3plural2" });
            t.Translations.Add(string.Empty, new[] { "emptyIdValue" });

            t.GetString("key1").Should().Be("value1");
            t.GetString("key2").Should().Be("value2");
            t.GetString("key3").Should().Be("value3plural1");
            t.GetString("notFoundKey2").Should().Be("notFoundKey2");
            t.GetString(string.Empty).Should().Be(string.Empty);
        }

        [Test]
        public void TestGetFormattableString()
        {
            var t = new Catalog();
            t.Translations.Add("key1", new[] { "value1" });
            t.Translations.Add("key{0}", new[] { "value{0}" });
            t.Translations.Add("key3", new[] { "value3plural1", "value3plural2" });
            t.Translations.Add(string.Empty, new[] { "emptyIdValue" });

            t.GetString($"key1").Should().Be("value1");
            t.GetString($"key{2}").Should().Be("value2");
            t.GetString(string.Empty).Should().Be(string.Empty);
        }

        [Test]
        public void TestGetStringFormat()
        {
            var t = new Catalog();

            t.GetString("Foo {0}", "bar").Should().Be("Foo bar");
            t.GetString("Foo {0} {1}", "bar", "baz").Should().Be("Foo bar baz");
            t.GetString("Foo {0} {1}", 1, 2).Should().Be("Foo 1 2");
        }

        [Test]
        public void TestGetFormattableStringFormat()
        {
            var t = new Catalog();

            t.GetString($"Foo {"bar"}").Should().Be("Foo bar");
            t.GetString($"Foo {"bar"} {"baz"}").Should().Be("Foo bar baz");
            t.GetString($"Foo {1} {2}").Should().Be("Foo 1 2");
        }

        [Test]
        public void TestGetStringFormatCulture()
        {
            var catalogEn = new Catalog(new CultureInfo("en-US"));
            var catalogRu = new Catalog(new CultureInfo("ru-RU"));

            catalogEn.GetString("Foo {0}", 1.23).Should().Be("Foo 1.23");
            catalogRu.GetString("Foo {0}", 1.23).Should().Be("Foo 1,23");
        }

        [Test]
        public void TestGetFormattableStringFormatCulture()
        {
            var catalogEn = new Catalog(new CultureInfo("en-US"));
            var catalogRu = new Catalog(new CultureInfo("ru-RU"));

            catalogEn.GetString($"Foo {1.23}").Should().Be("Foo 1.23");
            catalogRu.GetString($"Foo {1.23}").Should().Be("Foo 1,23");
        }

        [Test]
        public void TestGetPluralString()
        {
            var t = new Catalog(new CultureInfo("en-US"));
            t.Translations.Add("key1", new[] { "value1" });
            t.Translations.Add("key2plural1", new[] { "value2plural1", "value2plural2" });

            t.GetPluralString("key2plural1", "key2plural2", 1).Should().Be("value2plural1");
            t.GetPluralString("key1", "key1", 1).Should().Be("value1");
            t.GetPluralString("key1", "key1plural", 2).Should().Be("key1plural");

            t.GetPluralString("key3singular", "key3plural", 1).Should().Be("key3singular");
            t.GetPluralString("key3singular", "key3plural", 2).Should().Be("key3plural");
        }

        [Test]
        public void TestGetPluralStringFormat()
        {
            var t = new Catalog(new CultureInfo("en-US"));

            t.GetPluralString("You have {0} apple", "You have {0} apples", 1, 1).Should().Be("You have 1 apple");
            t.GetPluralString("You have {0} apple", "You have {0} apples", 2, 2).Should().Be("You have 2 apples");
            t.GetPluralString("You have {0} apple", "You have {0} apples", 0, 0).Should().Be("You have 0 apples");

            t.GetPluralString("{0} have {1} apple", "{0} have {1} apples", 1, "You", 1).Should().Be("You have 1 apple");
            t.GetPluralString("{0} have {1} apple", "{0} have {1} apples", 2, "You", 2).Should().Be("You have 2 apples");
            t.GetPluralString("{0} have {1} apple", "{0} have {1} apples", 0, "You", 0).Should().Be("You have 0 apples");
        }

        [Test]
        public void TestGetPluralStringInternational()
        {
            var t = new Catalog(new CultureInfo("ru-RU"));
            t.Translations.Add("You have {0} apple", new[] { "У Вас {0} яблоко", "У Вас {0} яблока", "У Вас {0} яблок" });

            t.GetPluralString("You have {0} apple", "You have {0} apples", 1, 1).Should().Be("У Вас 1 яблоко");
            t.GetPluralString("You have {0} apple", "You have {0} apples", 2, 2).Should().Be("У Вас 2 яблока");
            t.GetPluralString("You have {0} apple", "You have {0} apples", 3, 3).Should().Be("У Вас 3 яблока");
            t.GetPluralString("You have {0} apple", "You have {0} apples", 4, 4).Should().Be("У Вас 4 яблока");
            t.GetPluralString("You have {0} apple", "You have {0} apples", 5, 5).Should().Be("У Вас 5 яблок");
            t.GetPluralString("You have {0} apple", "You have {0} apples", 6, 6).Should().Be("У Вас 6 яблок");
            t.GetPluralString("You have {0} apple", "You have {0} apples", 11, 11).Should().Be("У Вас 11 яблок");
            t.GetPluralString("You have {0} apple", "You have {0} apples", 21, 21).Should().Be("У Вас 21 яблоко");

            t.GetPluralString("He has {0} apple", "He has {0} apples", 5, 5).Should().Be("He has 5 apples");
        }

        [Test]
        public void TestGetPluralStringFormatCulture()
        {
            var catalogEn = new Catalog(new CultureInfo("en-US"));
            var catalogRu = new Catalog(new CultureInfo("ru-RU"));

            catalogEn.GetPluralString("Foo {0}", "Foo {0}", (long)1.23, 1.23).Should().Be("Foo 1.23");
            catalogRu.GetPluralString("Foo {0}", "Foo {0}", (long)1.23, 1.23).Should().Be("Foo 1,23");
        }

        [Test]
        public void TestGetParticularString()
        {
            var t = new Catalog();
            t.Translations.Add("key1", new[] { "value1" });
            t.Translations.Add("context1" + Catalog.CONTEXTGLUE + "key1", new[] { "value2" });
            t.Translations.Add("context2" + Catalog.CONTEXTGLUE + "key1", new[] { "value3" });

            t.GetString("key1").Should().Be("value1");
            t.GetParticularString("context1", "key1").Should().Be("value2");
            t.GetParticularString($"context{2}", "key1").Should().Be("value3");
            t.GetParticularString("context3", "key1").Should().Be("key1");
        }

        [Test]
        public void TestGetParticularFormattableString()
        {
            var t = new Catalog();
            t.Translations.Add("key{0}", new[] { "value0_{0}" });
            t.Translations.Add("context1" + Catalog.CONTEXTGLUE + "key{0}", new[] { "value1_{0}" });
            t.Translations.Add("context1" + Catalog.CONTEXTGLUE + "key2", new[] { "value1_2" });
            t.Translations.Add("context2" + Catalog.CONTEXTGLUE + "key1", new[] { "value2" });

            t.GetString($"key{1}").Should().Be("value0_1");
            t.GetParticularString("context1", $"key{1}").Should().Be("value1_1");
            t.GetParticularString($"context{1}", $"key{2}").Should().Be("value1_2");
            t.GetParticularString($"context{1}", $"key2").Should().Be("value1_2");
            t.GetParticularString("context3", "key1").Should().Be("key1");
        }

        [Test]
        public void TestGetParticularStringFormat()
        {
            var t = new Catalog();

            t.GetParticularString("context", "Foo {0}", "bar").Should().Be("Foo bar");
            t.GetParticularString("context", "Foo {0} {1}", "bar", "baz").Should().Be("Foo bar baz");
        }

        [Test]
        public void TestGetParticularFormattableStringFormat()
        {
            var t = new Catalog();

            t.GetParticularString("context", $"Foo {"bar"}").Should().Be("Foo bar");
            t.GetParticularString("context", $"Foo {"bar"} {"baz"}").Should().Be("Foo bar baz");
        }

        [Test]
        public void TestGetParticularStringFormatCulture()
        {
            var catalogEn = new Catalog(new CultureInfo("en-US"));
            var catalogRu = new Catalog(new CultureInfo("ru-RU"));

            catalogEn.GetParticularString("context", "Foo {0}", 1.23).Should().Be("Foo 1.23");
            catalogRu.GetParticularString("context", "Foo {0}", 1.23).Should().Be("Foo 1,23");
        }

        [Test]
        public void TestGetParticularFormattableStringFormatCulture()
        {
            var catalogEn = new Catalog(new CultureInfo("en-US"));
            var catalogRu = new Catalog(new CultureInfo("ru-RU"));

            catalogEn.GetParticularString("context", $"Foo {1.23}").Should().Be("Foo 1.23");
            catalogRu.GetParticularString("context", $"Foo {1.23}").Should().Be("Foo 1,23");
        }

        [Test]
        public void TestGetParticularPluralString()
        {
            var t = new Catalog(new CultureInfo("en-US"));
            t.Translations.Add("context1" + Catalog.CONTEXTGLUE + "key1-1", new[] { "value1-1", "value1-2" });
            t.Translations.Add("context2" + Catalog.CONTEXTGLUE + "key1-1", new[] { "value2-1", "value2-2" });

            t.GetParticularPluralString("context1", "key1-1", "key1-2", 1).Should().Be("value1-1");
            t.GetParticularPluralString("context1", "key1-1", "key1-2", 2).Should().Be("value1-2");
            t.GetParticularPluralString("context2", "key1-1", "key1-2", 1).Should().Be("value2-1");
            t.GetParticularPluralString("context3", "key1-1", "key1-2", 1).Should().Be("key1-1");
        }

        [Test]
        public void TestGetParticularPluralFormattableString()
        {
            var t = new Catalog(new CultureInfo("en-US"));
            t.Translations.Add("context1" + Catalog.CONTEXTGLUE + "key{0}-1", new[] { "value{0}-1", "value{0}-2" });
            t.Translations.Add("context2" + Catalog.CONTEXTGLUE + "key{0}-1", new[] { "value2-1", "value2-2" });

            t.GetParticularPluralString("context1", $"key{1}-1", $"key{1}-2", 1).Should().Be("value1-1");
            t.GetParticularPluralString("context1", $"key{1}-1", $"key{1}-2", 2).Should().Be("value1-2");
            t.GetParticularPluralString("context1", $"key{1}-1", $"key{0}-2", 2).Should().Be("value0-2");
            t.GetParticularPluralString("context2", $"key{1}-1", $"key{1}-2", 1).Should().Be("value2-1");
            t.GetParticularPluralString("context2", $"key{1}-1", $"key{1}-2", 2).Should().Be("value2-2");
            t.GetParticularPluralString("context3", $"key1-1", $"key1-2", 1).Should().Be("key1-1");
            t.GetParticularPluralString("context3", $"key{1}-1", $"key1-2", 1).Should().Be("key1-1");
            t.GetParticularPluralString("context3", $"key1-1", $"key{1}-2", 2).Should().Be("key1-2");
        }

        [Test]
        public void TestGetParticularPluralStringFormat()
        {
            var t = new Catalog(new CultureInfo("en-US"));

            t.GetParticularPluralString("context", "Foo {0}", "Bar {0}", 1, "bar").Should().Be("Foo bar");
            t.GetParticularPluralString("context", "Foo {0}", "Bar {0}", 2, "bar").Should().Be("Bar bar");
            t.GetParticularPluralString("context", "Foo {0} {1}", "Bar {0} {1}", 1, "bar", "baz").Should().Be("Foo bar baz");
            t.GetParticularPluralString("context", "Foo {0} {1}", "Bar {0} {1}", 2, "bar", "baz").Should().Be("Bar bar baz");
        }

        [Test]
        public void TestGetParticularPluralFormattableStringFormat()
        {
            var t = new Catalog(new CultureInfo("en-US"));

            t.GetParticularPluralString("context", $"Foo {"bar"}", $"Bar {"bar"}", 1).Should().Be("Foo bar");
            t.GetParticularPluralString("context", $"Foo {"bar"}", $"Bar {"bar"}", 2).Should().Be("Bar bar");
            t.GetParticularPluralString("context", $"Foo {"bar"} {"baz"}", $"Bar {"bar"} {"baz"}", 1).Should().Be("Foo bar baz");
            t.GetParticularPluralString("context", $"Foo {"bar"} {"baz"}", $"Bar {"bar"} {"baz"}", 2).Should().Be("Bar bar baz");
        }

        [Test]
        public void TestGetParticularPluralStringFormatCulture()
        {
            var catalogEn = new Catalog(new CultureInfo("en-US"));
            var catalogRu = new Catalog(new CultureInfo("ru-RU"));

            catalogEn.GetParticularPluralString("context", "Foo {0}", "Foo {0}", (long)1.23, 1.23).Should().Be("Foo 1.23");
            catalogRu.GetParticularPluralString("context", "Foo {0}", "Foo {0}", (long)1.23, 1.23).Should().Be("Foo 1,23");
        }

        [Test]
        public void TestGetParticularPluralFormattableStringFormatCulture()
        {
            var catalogEn = new Catalog(new CultureInfo("en-US"));
            var catalogRu = new Catalog(new CultureInfo("ru-RU"));

            catalogEn.GetParticularPluralString("context", $"Bar {1.23}", $"Foo {1.23}", 1).Should().Be("Bar 1.23");
            catalogRu.GetParticularPluralString("context", $"Bar {1.23}", $"Foo {1.23}", 2).Should().Be("Foo 1,23");
        }

        [Test]
        public void TestProtectedGetString()
        {
            var t = new Catalog();
            t.Translations.Add("key1", new[] { "value1" });

            t.GetStringDefault("key1", null).Should().Be("value1");
            t.GetStringDefault("key2", null).Should().BeNull();
            t.GetStringDefault("key2", "defaultMessage").Should().Be("defaultMessage");
        }

        [Test]
        public void TestProtectedGetPluralString()
        {
            var t = new Catalog(new CultureInfo("en-US"));
            t.Translations.Add("key1", new[] { "value1" });

            t.GetPluralStringDefault("key1", "defaultSingular", "defaultPlural", 1).Should().Be("value1");
            t.GetPluralStringDefault("key1", "defaultSingular", "defaultPlural", 2).Should().Be("defaultPlural");
            t.GetPluralStringDefault("key2", "defaultSingular", "defaultPlural", 1).Should().Be("defaultSingular");
            t.GetPluralStringDefault("key2", "defaultSingular", "defaultPlural", 2).Should().Be("defaultPlural");
        }

        [Test]
        public void TestProtectedGetTranslations()
        {
            var t = new Catalog();
            t.Translations.Add("key1", new[] { "value1" });
            t.Translations.Add("key2", new[] { "value2" });
            t.Translations.Add("key3", new[] { "value3plural1", "value3plural2" });

            t.TryGetTranslations("key1").Should().Equal(new[] { "value1" });
            t.TryGetTranslations("key2").Should().Equal(new[] { "value2" });
            t.TryGetTranslations("key3").Should().Equal(new[] { "value3plural1", "value3plural2" });
            t.TryGetTranslations("key4").Should().BeNull();
        }

        [Test]
        [Arguments(1L, "1 файл", "1 файл на диске")]
        [Arguments(22L, "22 файла", "22 файла на диске")]
        [Arguments(5L, "5 файлов", "5 файлов на диске")]
        public void GetPluralStrings_When_ThePlainTextsHaveAPlaceholder_Then_ItIsTheCount(long count, string expected, string expectedInContext)
        {
            var catalog = new Catalog(new CultureInfo("ru-RU"));
            catalog.Translations.Add("{0} file", new[] { "{0} файл", "{0} файла", "{0} файлов" });
            catalog.Translations.Add("Disk" + Catalog.CONTEXTGLUE + "{0} file", new[] { "{0} файл на диске", "{0} файла на диске", "{0} файлов на диске" });

            catalog.GetPluralString("{0} file", "{0} files", count).Should().Be(expected);
            catalog.GetParticularPluralString("Disk", "{0} file", "{0} files", count).Should().Be(expectedInContext);
        }

        [Test]
        public void GetPluralStrings_When_ThePlainTextsHaveNoTranslation_Then_TheCountIsFormattedWithTheFormatProvider()
        {
            var catalog = new Catalog(new CultureInfo("da-DK"));

            catalog.GetPluralString("{0:N0} file", "{0:N0} files", 1234).Should().Be("1.234 files");
            catalog.GetParticularPluralString("Disk", "{0:N0} file", "{0:N0} files", 1234).Should().Be("1.234 files");
            catalog.FormatProvider = CultureInfo.InvariantCulture;
            catalog.GetParticularPluralString("Disk", "{0:N0} file", "{0:N0} files", 1234).Should().Be("1,234 files");
        }

        [Test]
        public void GetParticularString_When_ThereAreArguments_Then_TheyAreFormattedWithTheFormatProvider()
        {
            var catalog = new Catalog(new CultureInfo("da-DK")) { FormatProvider = CultureInfo.InvariantCulture };

            catalog.GetParticularString("Disk", "{0:N0} files", 1234).Should().Be("1,234 files");
            catalog.GetString("{0:N0} files", 1234).Should().Be("1,234 files");
        }

        [Test]
        public void GetPluralStrings_When_AnArgumentOfAnotherTypeFailedBefore_Then_ACountThatFitsIsStillFormatted()
        {
            const string Text = "{0:D3} box";
            const string PluralText = "{0:D3} boxes";
            var catalog = new Catalog(new CultureInfo("da-DK"));

            LocalizationManager.Default.GetFormattedPluralString("CatalogTest", null, Text, PluralText, 5, new object?[] { 5.0 }).Should().Be(PluralText, "a double has no D format");

            catalog.GetPluralString(Text, PluralText, 5).Should().Be("005 boxes");
            LocalizationManager.Default.GetFormattedPluralString("CatalogTest", null, Text, PluralText, 5, new object?[] { 5 }).Should().Be("005 boxes");
        }

        [Test]
        public void GetStrings_When_TheTranslationIsEmpty_Then_TheUntranslatedTextIsShownAsTheManagerDoes()
        {
            var catalog = new Catalog(new CultureInfo("da-DK"));
            catalog.Translations.Add("Open", new[] { string.Empty });
            catalog.Translations.Add("{0} file", new[] { "{0} fil", string.Empty });
            catalog.Translations.Add("Disk" + Catalog.CONTEXTGLUE + "{0} file", new[] { "{0} diskfil", string.Empty });

            catalog.GetString("Open").Should().Be("Open");
            catalog.GetPluralString("{0} file", "{0} files", 1).Should().Be("1 fil");
            catalog.GetPluralString("{0} file", "{0} files", 5).Should().Be("5 files");
            catalog.GetParticularPluralString("Disk", "{0} file", "{0} files", 1).Should().Be("1 diskfil");
            catalog.GetParticularPluralString("Disk", "{0} file", "{0} files", 5).Should().Be("5 files");
        }

        [Test]
        public void GetPluralStrings_When_OneTextIsInterpolatedAndTheOtherPlain_Then_ThePlainTextTakesTheCount()
        {
            var catalog = new Catalog(new CultureInfo("en-US"));
            var one = 1;
            var five = 5;

            catalog.GetPluralString($"{five} file", "{0} files", five).Should().Be("5 files");
            catalog.GetPluralString("{0} file", $"{one} files", one).Should().Be("1 file");
            catalog.GetParticularPluralString("Disk", $"{five} file", "{0} files", five).Should().Be("5 files");
            catalog.GetParticularPluralString("Disk", "{0} file", $"{one} files", one).Should().Be("1 file");
            catalog.GetPluralString($"{five} file", "{0 files", five).Should().Be("{0 files");
        }

        [Test]
        [Arguments("One file", "Many files", "Many files")]
        [Arguments("One {{file}}", "Many {{files}}", "Many {files}")]
        [Arguments("One {file", "Many {files", "Many {files")]
        [Arguments("{0} file in {1}", "{0} files in {1}", "{0} files in {1}")]
        public void GetPluralStrings_When_ThePlainTextsHaveNoValidPlaceholderForTheCount_Then_TheyDoNotThrow(string text, string pluralText, string expected)
        {
            var catalog = new Catalog(new CultureInfo("en-US"));

            catalog.GetPluralString(text, pluralText, 2).Should().Be(expected);
            catalog.GetParticularPluralString("Disk", text, pluralText, 2).Should().Be(expected);
        }

        [Test]
        public void GetPluralStrings_When_TheTranslationIsMalformed_Then_TheUntranslatedTextIsFormattedAsTheManagerDoes()
        {
            var catalog = new Catalog(new CultureInfo("en-US"));
            catalog.Translations.Add("{0} broken file", new[] { "{0 bad file", "{0} bad {1} files" });
            catalog.Translations.Add("Disk" + Catalog.CONTEXTGLUE + "{0} broken file", new[] { "{0 bad file on disk", "{0} bad {1} files on disk" });

            catalog.GetPluralString("{0} broken file", "{0} broken files", 1).Should().Be("1 broken file");
            catalog.GetPluralString("{0} broken file", "{0} broken files", 2).Should().Be("2 broken files");
            catalog.GetParticularPluralString("Disk", "{0} broken file", "{0} broken files", 1).Should().Be("1 broken file");
            catalog.GetParticularPluralString("Disk", "{0} broken file", "{0} broken files", 2).Should().Be("2 broken files");
        }
}