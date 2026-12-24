// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NameTableTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Tests;

using System;
using System.Collections.Generic;
using System.Linq;
using AwesomeAssertions;
using Sundew.GetText.Internal;
using TUnit.Core;

/// <summary>
/// The argument names at run time: how a XAML file is identified and how its entries are found.
/// </summary>
public class NameTableTest
{
    [Test]
    public void FindByUri_When_TheUriDiffersInCase_Then_TheFileIsFoundAndAnAlternateUriToo()
    {
        var table = new NameTable();
        var root = table.Root("Probe", "ms-appx:///Themes/Generic.xaml", new[] { "ms-resource:///Files/themes/generic.xaml" }, null, false, null, "Views/File1.xaml");

        table.FindByUri("MS-APPX:///themes/generic.xaml").Should().Be(root);
        table.FindByUri("ms-resource:///Files/themes/generic.xaml").Should().Be(root);
        table.FindByUri("ms-appx:///Other.xaml").Should().BeNull();
    }

    [Test]
    [Arguments(unchecked((int)0x80004005), true)]
    [Arguments(unchecked((int)0x80004002), false)]
    [Arguments(unchecked((int)0x8000FFFF), false)]
    public void FindAfterRootObjectThrew_When_TheHResultIsEFailOrNot_Then_OnlyEFailMeansAppXaml(int hresult, bool found)
    {
        var table = new NameTable();
        var app = table.Root("Probe", "ms-appx:///App.xaml", null, "Probe.App", true, null, "Views/File2.xaml");

        table.FindAfterRootObjectThrew(hresult).Should().Be(found ? app : null);
    }

    [Test]
    public void FindByClass_When_TheRootIsADerivedType_Then_TheFirstRegisteredBaseTypeIsFound()
    {
        var table = new NameTable();
        var page = table.Root("Probe", null, null, "Probe.Views.BasePage", false, null, "Views/File3.xaml");

        table.FindByClass(new (string, string?)[] { ("Probe.Views.DerivedPage", "Probe"), ("Probe.Views.BasePage", "Probe"), ("Microsoft.UI.Xaml.Controls.Page", "Microsoft.WinUI") }).Should().Be(page);
        table.FindByClass(new (string, string?)[] { ("Probe.Views.Other", "Probe") }).Should().BeNull();
    }

    [Test]
    public void FindByFingerprint_When_TheKeysMatchExactly_Then_TheDictionaryIsFound()
    {
        var table = new NameTable();
        var generic = table.Root("Probe", null, null, null, false, new object[] { "Greeting", typeof(Uri) }, "Views/File4.xaml");
        var keys = new HashSet<object> { "Greeting", typeof(Uri) };

        table.FindByFingerprint(2, keys.Contains, "Probe").Should().Be(generic);
    }

    [Test]
    public void FindByFingerprint_When_TheDictionaryHasMoreKeys_Then_TheSubsetIsRejected()
    {
        var table = new NameTable();
        table.Root("Probe", null, null, null, false, new object[] { "Greeting" }, "Views/File5.xaml");
        var keys = new HashSet<object> { "Greeting", "Other" };

        table.FindByFingerprint(2, keys.Contains, "Probe").Should().BeNull();
    }

    [Test]
    public void FindByFingerprint_When_TwoDictionariesMatch_Then_NeitherIsChosen()
    {
        var table = new NameTable();
        table.Root("Probe", null, null, null, false, new object[] { "Greeting" }, "Themes/Generic.xaml");
        table.Root("Probe", null, null, null, false, new object[] { "Greeting" }, "Themes/Other.xaml");
        var keys = new HashSet<object> { "Greeting" };

        table.FindByFingerprint(1, keys.Contains, "Probe").Should().BeNull();
    }

    [Test]
    public void FindByFingerprint_When_TheUsageIsAnotherAssemblysExtension_Then_TheLookalikeIsNotTakenForTheTheme()
    {
        var table = new NameTable();
        var library = table.Root("Probe.Library", null, null, null, false, new object[] { "Greeting" }, "Themes/Generic.xaml");
        var keys = new HashSet<object> { "Greeting" };

        table.FindByFingerprint(1, keys.Contains, "Probe.App").Should().BeNull();
        table.FindByFingerprint(1, keys.Contains, "Probe.Library").Should().Be(library);
    }

    [Test]
    public void FindByClass_When_TwoAssembliesHaveTheSameXClass_Then_EachRootIsFoundByItsAssembly()
    {
        var table = new NameTable();
        var first = table.Root("Probe.A", null, null, "Shared.SameNameWindow", false, null, "SameName/SameNameWindow.xaml");
        var second = table.Root("Probe.B", null, null, "Shared.SameNameWindow", false, null, "SameName/SameNameWindow.xaml");

        first.Should().NotBe(second);
        table.FindByClass(new (string, string?)[] { ("Shared.SameNameWindow", "Probe.A") }).Should().Be(first);
        table.FindByClass(new (string, string?)[] { ("Shared.SameNameWindow", "Probe.B") }).Should().Be(second);
        table.FindByClass(new (string, string?)[] { ("Shared.SameNameWindow", "Probe.C") }).Should().BeNull();
    }

    [Test]
    public void Root_When_FilesHaveNeitherUriNorXClass_Then_EachFileIsItsOwnRoot()
    {
        var table = new NameTable();
        var first = table.Root("Probe", null, null, null, false, new object[] { "A" }, "Themes/Light.xaml");
        var second = table.Root("Probe", null, null, null, false, new object[] { "B" }, "Themes/Dark.xaml");

        first.Should().NotBe(second);
    }

    [Test]
    public void FindByFingerprint_When_ReadingTheDictionaryThrows_Then_NothingMatches()
    {
        var table = new NameTable();
        table.Root("Probe", null, null, null, false, new object[] { "Greeting" }, "Views/File8.xaml");

        table.FindByFingerprint(1, _ => throw new InvalidOperationException("re-entered"), "Probe").Should().BeNull();
    }

    [Test]
    public void Find_When_AnEntryHasAnXName_Then_ItWinsForThatElementAndTheDefaultForOthers()
    {
        var table = new NameTable();
        var root = table.Root("Probe", "ms-appx:///Views/Main.xaml", null, "Probe.Views.Main", false, null, "Views/File9.xaml");
        table.Register(root, null, "{Done} of {Total}", null, null, new ArgumentNameEntry(new[] { "Done", "Total" }, null));
        table.Register(root, null, "{Done} of {Total}", null, "second", new ArgumentNameEntry(new[] { "Total", "Done" }, null));

        table.Knows(null, "{Done} of {Total}", null).Should().BeTrue();
        table.Knows("Other", "{Done} of {Total}", null).Should().BeFalse();
        table.Find(root, null, "{Done} of {Total}", null, "second")!.Names.Should().Equal("Total", "Done");
        table.Find(root, null, "{Done} of {Total}", null, "first")!.Names.Should().Equal("Done", "Total");
        table.Find(null, null, "{Done} of {Total}", null, null).Should().BeNull();
    }

    [Test]
    public void Find_When_TwoRegistrationsDisagree_Then_NoEntryIsFound()
    {
        var table = new NameTable();
        var root = table.Root("Probe", "ms-appx:///Views/Main.xaml", null, null, false, null, "Views/File10.xaml");
        table.Register(root, null, "{A} {B}", null, null, new ArgumentNameEntry(new[] { "A", "B" }, null));
        table.Register(root, null, "{A} {B}", null, null, new ArgumentNameEntry(new[] { "B", "A" }, null));

        table.Find(root, null, "{A} {B}", null, null).Should().BeNull();
        table.Count.Should().Be(1);
    }

    [Test]
    public void Find_When_TheSameEntryIsRegisteredTwice_Then_ItIsFound()
    {
        var table = new NameTable();
        var root = table.Root("Probe", "ms-appx:///Views/Main.xaml", null, null, false, null, "Views/File11.xaml");
        table.Register(root, null, "{A} {B}", null, null, new ArgumentNameEntry(new[] { "A", "B" }, null));
        table.Register(root, null, "{A} {B}", null, null, new ArgumentNameEntry(new[] { "A", "B" }, null));

        table.Find(root, null, "{A} {B}", null, null)!.Names.ToArray().Should().Equal("A", "B");
    }
}
