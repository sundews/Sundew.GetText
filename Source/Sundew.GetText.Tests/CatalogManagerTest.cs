// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogManagerTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests;

using System;
using System.Globalization;
using System.IO;
using AwesomeAssertions;
using TUnit.Core;

/// <summary>
/// The CatalogManager fixes of phase 1: catalogs are cached per UI culture and loaded for it (decision 6), the default folder is the
/// application folder, and the domain can be given explicitly (NativeAOT section of the plan).
/// </summary>
[NotInParallel("ProcessWideState")]
public class CatalogManagerTest
{
    private const string Domain = "CatalogManagerTest";

    public enum Marker
    {
        None,
    }

    [Test]
    public void GetCatalog_When_TheUICultureChangesButNotTheCulture_Then_TheCatalogOfTheNewUICultureIsReturned()
    {
        using var catalogFile = CatalogFile.Copy(Domain);
        var culture = CultureInfo.CurrentCulture;
        var uiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CatalogManager.SetCatalogDomainPattern(CatalogDomainPattern.Static, Domain);
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ru-RU");
            var russian = CatalogManager.GetCatalog(Domain);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");
            var german = CatalogManager.GetCatalog(Domain);

            russian.CultureInfo.Name.Should().Be("ru-RU");
            russian.GetString("test").Should().Be("тест");
            german.Should().NotBeSameAs(russian);
            german.CultureInfo.Name.Should().Be("de-DE");
            german.GetString("test").Should().Be("test");
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = uiCulture;
            CatalogManager.SetCatalogDomainPattern(CatalogDomainPattern.AssemblyName, null);
        }
    }

    [Test]
    public void Catalog_When_TheDomainIsTheAssemblyName_Then_TheCatalogIsLoadedFromTheApplicationFolder()
    {
        var assemblyName = typeof(CatalogManagerTest).Assembly.GetName().Name!;
        using var catalogFile = CatalogFile.Copy(assemblyName);
        var uiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CatalogManager.SetCatalogDomainPattern(CatalogDomainPattern.AssemblyName, null);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ru-RU");

            var fromType = CatalogManager<Marker>.Catalog;
            var fromAssembly = CatalogManager.GetCatalog(typeof(CatalogManagerTest).Assembly);

            fromType.GetString("test").Should().Be("тест");
            fromAssembly.Should().BeSameAs(fromType);
        }
        finally
        {
            CultureInfo.CurrentUICulture = uiCulture;
            CatalogManager.SetCatalogDomainPattern(CatalogDomainPattern.AssemblyName, null);
        }
    }

    [Test]
    public void GetCatalog_When_TheDomainIsEmpty_Then_AnEmptyCatalogIsReturned()
    {
        var catalog = CatalogManager.GetCatalog(string.Empty);

        catalog.Translations.Should().BeEmpty();
        catalog.GetString("test").Should().Be("test");
    }

    /// <summary>
    /// A copy of the UTF-8 test catalog in the application folder, at ru-RU/&lt;domain&gt;.mo, deleted again when disposed.
    /// </summary>
    private sealed class CatalogFile : IDisposable
    {
        private readonly string path;

        private CatalogFile(string path)
        {
            this.path = path;
        }

        public static CatalogFile Copy(string domain)
        {
            var folder = Path.Combine(AppContext.BaseDirectory, "ru-RU");
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, domain + ".mo");
            File.Copy(Path.Combine(AppContext.BaseDirectory, "TestResources", "locales", "ru_RU", "Test.mo"), path, true);
            return new CatalogFile(path);
        }

        public void Dispose()
        {
            File.Delete(this.path);
            var folder = Path.GetDirectoryName(this.path)!;
            if (Directory.GetFileSystemEntries(folder).Length == 0)
            {
                Directory.Delete(folder);
            }
        }
    }
}
