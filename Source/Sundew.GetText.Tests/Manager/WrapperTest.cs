// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WrapperTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System.Runtime.CompilerServices;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Wrapper methods of the project's own, declared with SundewGetTextAlias: the analyzer accepts their bodies, and they look up what the
/// shorthand looks up. Say, SayC, SayN and SayNC are generated beside the shorthand.
/// </summary>
[NotInParallel("CatalogRefresh")]
public class WrapperTest
{
    [Test]
    public void Tr_When_CalledWithAnInterpolatedText_Then_TheHoleKeepsItsName()
    {
        var name = "Ann";

        Tr($"Hello {name}").Id.Should().Be(L($"Hello {name}").Id).And.Be("Hello {name}");
    }

    [Test]
    public void TrN_When_TheCountIsSet_Then_TheHoleWrittenLikeTheCallersCountIsReplaced()
    {
        LocalizationManager.Current.Culture = Cultures.Danish;
        var done = 2;
        var total = 1;

        var files = TrN($"{done} of {total} file", $"{done} of {total} files", total);
        files.Count = 9;

        files.Text.Should().Be("2 of 9 files");
    }

    [Test]
    public void Say_When_TheWrapperIsGenerated_Then_ItTranslatesInTheDomainOfTheProjectLikeTheShorthand()
    {
        var manager = LocalizationManager.Current;
        manager.Culture = Cultures.Danish;
        var user = "Ann";
        var count = 2;

        var open = Say("Open");
        var files = SayN($"{count} file", $"{count} files", count);

        open.Text.Should().Be("Åbn");
        Tell("Open").Text.Should().Be("Åbn");
        Say($"Signed in as {user}").Text.Should().Be("Logget ind som Ann");
        Say(Localizable("Open")).Text.Should().Be("Åbn");
        SayC("Menu", "Open").Text.Should().Be("Åbn (menu)");
        SayNC("Disk", $"{count} file", $"{count} files", count).Text.Should().Be("2 filer på disken");
        files.Text.Should().Be("2 filer");
        files.Count = 1;
        files.Text.Should().Be("1 fil");
        manager.Culture = Cultures.French;
        open.Text.Should().Be("Ouvrir");
    }

    private static LocalizedText Tr(LocalizeFormat text) => L(text);

    private static LocalizedPlural TrN(LocalizeFormat text, LocalizeFormat plural, long count, [CallerArgumentExpression(nameof(count))] string? countText = null)
        => LN(text, plural, count, countText);
}
