// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ScopeTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System;
using System.Threading.Tasks;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// <see cref="LocalizationManager.Use"/> scopes (design 5.5). The outermost scope of each test is the one <see cref="LocalizationIsolation"/> opened.
/// </summary>
public class ScopeTest
{
    [Test]
    public void Use_When_Nested_Then_TheInnermostOpenScopeIsCurrent()
    {
        var outer = LocalizationManager.Current;
        var a = new LocalizationManager(Cultures.Danish);
        var b = new LocalizationManager(Cultures.French);

        using (a.Use())
        {
            LocalizationManager.Current.Should().BeSameAs(a);
            using (b.Use())
            {
                LocalizationManager.Current.Should().BeSameAs(b);
            }

            LocalizationManager.Current.Should().BeSameAs(a);
        }

        LocalizationManager.Current.Should().BeSameAs(outer);
    }

    [Test]
    public void Dispose_When_OutOfOrder_Then_NothingThrowsAndTheFlowReturnsToTheFirstOpenAncestor()
    {
        var outer = LocalizationManager.Current;
        var a = new LocalizationManager(Cultures.Danish);
        var b = new LocalizationManager(Cultures.French);
        var scopeA = a.Use();
        var scopeB = b.Use();

        scopeA.Dispose();
        LocalizationManager.Current.Should().BeSameAs(b);
        scopeB.Dispose();

        LocalizationManager.Current.Should().BeSameAs(outer);
    }

    [Test]
    public void Dispose_When_CalledTwice_Then_NothingThrows()
    {
        var outer = LocalizationManager.Current;
        var scope = new LocalizationManager(Cultures.Danish).Use();

        scope.Dispose();
        var act = () => scope.Dispose();

        act.Should().NotThrow();
        LocalizationManager.Current.Should().BeSameAs(outer);
    }

    [Test]
    public async Task Dispose_When_CalledFromAnotherFlow_Then_TheScopeIsSkipped()
    {
        var outer = LocalizationManager.Current;
        var scope = new LocalizationManager(Cultures.Danish).Use();

        await Task.Run(() => scope.Dispose());

        LocalizationManager.Current.Should().BeSameAs(outer);
    }

    [Test]
    public async Task Use_When_WorkIsStarted_Then_TheScopeFlowsIntoTaskRunAndAfterAwait()
    {
        var a = new LocalizationManager(Cultures.Danish);
        using var scope = a.Use();

        var insideTask = await Task.Run(() => LocalizationManager.Current);
        await Task.Yield();

        insideTask.Should().BeSameAs(a);
        LocalizationManager.Current.Should().BeSameAs(a);
    }

    [Test]
    public async Task Use_When_CalledInsideAnAsyncMethod_Then_ItDoesNotFlowOut()
    {
        var outer = LocalizationManager.Current;
        var a = new LocalizationManager(Cultures.Danish);

        var inside = await UseInside(a);

        inside.Should().BeSameAs(a);
        LocalizationManager.Current.Should().BeSameAs(outer);
    }

    [Test]
    public void Text_When_TheScopeHasClosed_Then_TheTextKeepsTheManagerItWasCreatedWith()
    {
        var a = new LocalizationManager(Cultures.Danish);
        LocalizedText open;
        using (a.Use())
        {
            open = L("Open");
        }

        LocalizationManager.Current.Culture = Cultures.German;
        a.Culture = Cultures.French;

        open.Manager.Should().BeSameAs(a);
        open.Value.Should().Be("Ouvrir");
        L("Open").Value.Should().Be("Öffnen");
    }

    private static async Task<LocalizationManager> UseInside(LocalizationManager manager)
    {
        manager.Use();
        await Task.Yield();
        return LocalizationManager.Current;
    }
}
