// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DomainTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests;

using System;
using AwesomeAssertions;
using Sundew.GetText.Avalonia.Tests.Infrastructure;
using Sundew.GetText.Internal;
using TUnit.Core;

/// <summary>
/// The catalog domain of Avalonia XAML (decision 25): Domain=, a library's own extension, the avares:// URI of the XAML file, the application.
/// </summary>
[NotInParallel]
public class DomainTest
{
    [Test]
    public void ApplicationDomain_When_TheGeneratorRanOnThisApplication_Then_ItIsTheApplicationsDomain()
    {
        XamlDomain.ApplicationDomain.Should().Be(TestCatalogs.TestDomain);
    }

    [Test]
    public void ResolveDomain_When_DomainIsSet_Then_ItWins()
    {
        Resolve("Explicit", "Library", new Uri("avares://Other/a.axaml")).Should().Be("Explicit");
    }

    [Test]
    public void ResolveDomain_When_TheExtensionIsALibrarys_Then_ItsAssemblyDomainWins()
    {
        Resolve(null, "Library", new Uri("avares://Other/a.axaml")).Should().Be("Library");
    }

    [Test]
    public void ResolveDomain_When_TheXamlHasAnAvaresUri_Then_TheAssemblyInItIsTheDomain()
    {
        Resolve(null, null, new Uri("avares://Some.Library/Themes/Card.axaml")).Should().Be("Some.Library");
    }

    [Test]
    public void ResolveDomain_When_NothingNamesAnAssembly_Then_TheApplicationDomainIsUsed()
    {
        Resolve(null, null, null).Should().Be(TestCatalogs.TestDomain);
    }

    private static string Resolve(string? domain, string? assemblyDomain, Uri? uri)
    {
        var usage = new ExtensionUsage(new LocalizeExtension("Open"), "Open", null, false, null, domain, assemblyDomain, null, null, [], new object?[10], []);
        return AvaloniaLocalization.ResolveDomain(usage, new TestServiceProvider(null, null, uri));
    }
}
