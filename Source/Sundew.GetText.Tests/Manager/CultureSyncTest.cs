// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CultureSyncTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System.Globalization;
using AwesomeAssertions;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// <see cref="LocalizationManager.SynchronizeUICulture"/> (decision 3): off by default; on, it sets the UI cultures, which are process-wide state.
/// </summary>
[NotInParallel("ProcessWideState")]
public class CultureSyncTest
{
    [Test]
    public void Culture_When_SynchronizeUICultureIsOff_Then_TheUICulturesAreUnchanged()
    {
        var uiCulture = CultureInfo.CurrentUICulture;
        var defaultUICulture = CultureInfo.DefaultThreadCurrentUICulture;
        var culture = CultureInfo.CurrentCulture;
        var manager = new LocalizationManager(Cultures.Danish);
        manager.SynchronizeUICulture.Should().BeFalse();

        manager.Culture = Cultures.French;

        CultureInfo.CurrentUICulture.Should().BeSameAs(uiCulture);
        CultureInfo.DefaultThreadCurrentUICulture.Should().BeSameAs(defaultUICulture);
        CultureInfo.CurrentCulture.Should().BeSameAs(culture);
    }

    [Test]
    public void Culture_When_SynchronizeUICultureIsOn_Then_TheUICulturesAreSetButNotTheFormattingCulture()
    {
        var uiCulture = CultureInfo.CurrentUICulture;
        var defaultUICulture = CultureInfo.DefaultThreadCurrentUICulture;
        var culture = CultureInfo.CurrentCulture;
        try
        {
            var manager = new LocalizationManager(Cultures.Danish) { SynchronizeUICulture = true };

            manager.Culture = Cultures.French;

            CultureInfo.CurrentUICulture.Should().BeSameAs(Cultures.French);
            CultureInfo.DefaultThreadCurrentUICulture.Should().BeSameAs(Cultures.French);
            CultureInfo.CurrentCulture.Should().BeSameAs(culture);
        }
        finally
        {
            CultureInfo.CurrentUICulture = uiCulture;
            CultureInfo.DefaultThreadCurrentUICulture = defaultUICulture;
        }
    }
}
