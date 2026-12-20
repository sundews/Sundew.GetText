// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MoAstPluralLoaderTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Loaders;

using System.Globalization;
using System.IO;
using AwesomeAssertions;
using TUnit.Core;
using Sundew.GetText.Loaders;
using System.Collections.Generic;

[NotInParallel("ProcessWideState")]
public class MoAstPluralLoaderTest
{
    private readonly string localesDir;

    public MoAstPluralLoaderTest()
    {
        this.localesDir = Path.Combine(Directory.GetCurrentDirectory(), Path.Combine("TestResources", "locales"));
    }

    public static IEnumerable<object[]> GetTestAstPluralRuleGeneratorData()
    {
        yield return new object[] { 1, "1 минута" };
        yield return new object[] { 2, "2 минуты" };
        yield return new object[] { 3, "3 минуты" };
        yield return new object[] { 4, "4 минуты" };
        yield return new object[] { 5, "5 минут" };
        yield return new object[] { 6, "6 минут" };
        yield return new object[] { 7, "7 минут" };
        yield return new object[] { 8, "8 минут" };
        yield return new object[] { 9, "9 минут" };
        yield return new object[] { 10, "10 минут" };
        yield return new object[] { 11, "11 минут" };
        yield return new object[] { 21, "21 минута" };
        yield return new object[] { 22, "22 минуты" };
        yield return new object[] { 25, "25 минут" };
        yield return new object[] { 101, "101 минута" };
    }

    [Test]
    public void TestAstPluralRuleGenerator()
    {
        using (var stream = File.OpenRead(Path.Combine(this.localesDir, Path.Combine("ru_RU", "Test.mo"))))
        {
            var ignoredConflictingCulture = new CultureInfo("en-US");
            var t = new Catalog(new MoAstPluralLoader(stream), ignoredConflictingCulture);

            foreach (object[] mapping in GetTestAstPluralRuleGeneratorData())
            {
                t.GetPluralString("{0} minute", "{0} minutes", (int)mapping[0], (int)mapping[0]).Should().Be((string)mapping[1]);
            }
        }
    }
}
