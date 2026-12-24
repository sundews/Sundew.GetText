// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogPropertyTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Internal;

using System;
using System.Collections.Generic;
using AwesomeAssertions;
using Sundew.GetText.Internal;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// When <see cref="CatalogProperty{T}"/> computes and announces its value. A registration changes the version it follows, so the tests must not
/// run alongside others that register catalogs.
/// </summary>
[NotInParallel]
public class CatalogPropertyTest
{
    [Test]
    public void Update_When_TheValueWasNotRead_Then_NothingIsComputedOrAnnounced()
    {
        var computed = new Computed();
        var property = computed.Property;

        ChangeRegistrations();

        property.Update().Should().BeFalse();
        computed.Count.Should().Be(0);
    }

    [Test]
    public void Update_When_TheValueChanged_Then_ItIsAnnouncedOnce()
    {
        var computed = new Computed();
        var property = computed.Property;
        property.Get().Should().Be(1);
        computed.Value = 2;
        property.Get().Should().Be(1, "no registration changed");
        computed.Count.Should().Be(1);

        ChangeRegistrations();

        property.Update().Should().BeTrue();
        property.Update().Should().BeFalse();
        property.Get().Should().Be(2);
        ChangeRegistrations();
        property.Update().Should().BeFalse("the value is the same");
    }

    [Test]
    public void Update_When_AValueWasReadBeforeItWasAnnouncedAndChangedBack_Then_ItIsAnnounced()
    {
        var computed = new Computed();
        var property = computed.Property;
        property.Get().Should().Be(1);
        computed.Value = 2;
        ChangeRegistrations();
        property.Get().Should().Be(2);
        computed.Value = 1;
        ChangeRegistrations();

        property.Update().Should().BeTrue("the last reader got 2");
        property.Update().Should().BeFalse();
    }

    private static void ChangeRegistrations()
    {
        LocalizationManager.RegisterCatalogs("Test." + Guid.NewGuid().ToString("N"), new DictionaryCatalogSource()).Dispose();
    }

    private sealed class Computed
    {
        public Computed()
        {
            this.Property = new CatalogProperty<int>(this.Compute, static (left, right) => left == right);
        }

        public CatalogProperty<int> Property { get; }

        public int Value { get; set; } = 1;

        public int Count { get; private set; }

        private int Compute(List<CatalogLoadFailed> failures)
        {
            this.Count++;
            return this.Value;
        }
    }
}
