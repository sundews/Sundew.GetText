// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EncodingTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Loaders;

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AwesomeAssertions;
using Sundew.GetText.Loaders;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Code page charsets are opt in: the app registers <see cref="CodePagesEncodingProvider"/>, and a catalog in a charset .NET
/// does not know fails with a message that says how to register it.
/// </summary>
/// <remarks>
/// Registering the provider is process-wide and cannot be undone, and other tests register it too, so "KOI8-R fails without the provider"
/// is checked by the NativeAOT tester in a fresh process. Registering it again changes nothing, so the tests need no isolation.
/// </remarks>
public class EncodingTest
{
    [Test]
    public void Parse_When_TheCatalogIsKoi8RAndTheAppRegisteredTheProvider_Then_ItLoads()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "TestResources", "locales", "ru_RU", "Test_KOI8-R.mo"));

        var parsedFile = MoFileParser.Parse(stream);

        parsedFile.Encoding!.WebName.Should().Be("koi8-r");
        parsedFile.Translations["test"].Should().Equal("тест");
        parsedFile.Translations["{0} minute"].Should().Equal("{0} минута", "{0} минуты", "{0} минут");
    }

    [Test]
    public void Parse_When_TheCharsetIsUnknown_Then_CatalogLoadingExceptionNamesTheCharsetAndHowToRegisterCodePages()
    {
        var bytes = MoWriter.Write("Content-Type: text/plain; charset=x-nonexistent\n", new[] { new KeyValuePair<string, string[]>("Open", new[] { "Åbn" }) });
        using var stream = new MemoryStream(bytes);

        var act = () => MoFileParser.Parse(stream);

        act.Should().Throw<CatalogLoadingException>()
            .WithMessage("*x-nonexistent*")
            .WithMessage("*Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)*");
    }

    [Test]
    [Arguments("Content-Type: text/plain; charset=UTF-8\n")]
    [Arguments("Content-Type: text/plain\n")]
    [Arguments("Language: da\n")]
    public void Parse_When_TheHeaderNamesUtf8OrNoCharset_Then_TheTextsAreReadAsUtf8(string header)
    {
        var bytes = MoWriter.Write(header, new[] { new KeyValuePair<string, string[]>("Open", new[] { "Åbn" }) });
        using var stream = new MemoryStream(bytes);

        var parsedFile = MoFileParser.Parse(stream);

        parsedFile.Translations["Open"].Should().Equal("Åbn");
    }
}
