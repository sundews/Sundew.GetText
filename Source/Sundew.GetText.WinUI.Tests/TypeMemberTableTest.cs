// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TypeMemberTableTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Tests;

using System;
using System.IO;
using AwesomeAssertions;
using Sundew.GetText.Internal;
using TUnit.Core;

/// <summary>
/// The property table lookup over <see cref="Type"/>.
/// </summary>
public class TypeMemberTableTest
{
    [Test]
    public void Find_When_TheDeclaringTypeDerives_Then_BaseTypesAreWalkedAndAMissIsNotCached()
    {
        var table = new TypeMemberTable<string>();
        table.Add("A", typeof(Stream), "Length", "stream length");

        table.Find(typeof(MemoryStream), "Length", null).Should().Be("stream length");
        table.Find(null, "Length", typeof(FileStream)).Should().Be("stream length");
        table.Find(typeof(MemoryStream), "Capacity", null).Should().BeNull();

        table.Add("B", typeof(MemoryStream), "Capacity", "capacity");

        table.Find(typeof(MemoryStream), "Capacity", null).Should().Be("capacity");
        table.Sources.Should().Equal("A", "B");
        table.Count.Should().Be(2);
    }

    [Test]
    public void Add_When_TheSamePropertyIsAddedTwice_Then_TheFirstWins()
    {
        var table = new TypeMemberTable<string>();
        table.Add("A", typeof(Stream), "Length", "first");
        table.Add("B", typeof(Stream), "Length", "second");

        table.Find(typeof(Stream), "Length", null).Should().Be("first");
    }
}
