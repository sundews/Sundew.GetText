// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestCatalogData.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Infrastructure;

using System.Collections.Generic;

/// <summary>
/// The source of truth of the test catalogs (design 8.1). The MO files of this test project are written from this data by <see cref="MoWriter"/>;
/// the catalogs of Sundew.GetText.Development.SampleLibrary are .po files kept by sgx and compiled by the build (msgfmt -c). <see cref="TestCatalogFilesTest"/>
/// checks that both still match this data.
/// </summary>
public static class TestCatalogData
{
    /// <summary>The domain of this test assembly (its assembly name).</summary>
    public const string TestDomain = "Sundew.GetText.Tests";

    /// <summary>The domain of Sundew.GetText.Development.SampleLibrary.</summary>
    public const string LibraryDomain = "Sundew.GetText.Development.SampleLibrary";

    /// <summary>The domain of the embedded catalogs that only the source tests look up.</summary>
    public const string MessagesDomain = "Messages";

    /// <summary>Two forms, the first for one (Danish, German).</summary>
    public const string TwoForms = "nplurals=2; plural=(n != 1);";

    /// <summary>Two forms, the first for zero and one (French).</summary>
    public const string French = "nplurals=2; plural=(n > 1);";

    /// <summary>The gettext formula for Russian.</summary>
    public const string Russian = "nplurals=3; plural=(n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2);";

    /// <summary>A formula that is not built in, used without the plural generator (the closure compiler path).</summary>
    public const string LibraryBreton = "nplurals=3; plural=n%10==1 ? 0 : n%10==2 ? 1 : 2;";

    /// <summary>A formula that is not built in, turned into a method by the plural generator in the NativeAOT tester (its br.po, which the build compiles).</summary>
    public const string AotTesterBreton = "nplurals=4; plural=n==0 ? 0 : n==1 ? 1 : n<=5 ? 2 : 3;";

    /// <summary>
    /// Gets every test catalog, by the path of its MO file (for Sundew.GetText.Development.SampleLibrary, the path of its .po with .mo).
    /// </summary>
    public static IReadOnlyList<TestCatalogFile> Files { get; } = new[]
    {
        new TestCatalogFile(
            "Sundew.GetText.Tests/Catalogs/da.mo",
            "da",
            TwoForms,
            new[]
            {
                T("Open", "Åbn"),
                C("Menu", "Open", "Åbn (menu)"),
                T("Save", "Gem"),
                T("Close", "Luk"),
                P("{0} file", "{0} files", "{0} fil", "{0} filer"),
                CP("Disk", "{0} file", "{0} files", "{0} fil på disken", "{0} filer på disken"),
                P("One file", "{0} files", "Én fil", "{0} filer"),
                P("{0} has one file", "{0} has {1} files", "{0} har én fil", "{0} har {1} filer"),
                T("Signed in as {0}", "Logget ind som {0}"),
                T("Balance: {0:N2}", "Saldo: {0:N2}"),
                T("Hello {0}", "Hej {0}"),
                T("Status: {0}", "Tilstand: {0}"),
                T("Broken {0}", "Ødelagt {1}"),
                T("Bad {1}", "Dårlig {1}"),
                C("Status", "Idle", "Ledig"),
                C("Status", "In progress", "I gang"),
                C("StatusShort", "In progress", "Igang"),

                // The named msgids of the C# shorthand (decision: named msgids at run time); the numbered ones above serve the string API.
                P("{count} file", "{count} files", "{count} fil", "{count} filer"),
                CP("Disk", "{count} file", "{count} files", "{count} fil på disken", "{count} filer på disken"),
                P("{name} has one file", "{name} has {count} files", "{name} har én fil", "{name} har {count} filer"),
                P("{total} file", "{total} files", "{total} fil", "{total} filer"),
                T("Signed in as {name}", "Logget ind som {name}"),
                T("Signed in as {user}", "Logget ind som {user}"),
                T("Balance: {0}", "Saldo: {0}"),
                T("Hello {day}", "Hej {day}"),
                T("Hello {count}", "Hej {count}"),
                T("Status: {status}", "Tilstand: {status}"),
                T("Status: {Connection.Disconnected}", "Tilstand: {Connection.Disconnected}"),

                // The named msgid step of the NativeAOT tester: reordered names, a format of the translator's and named plural forms.
                T("{done} of {total} files copied", "{total} filer, {done} kopieret"),
                T("{size} MB free", "{size:.1f} MB ledig"),
                P("{count} file in {dir}", "{count} files in {dir}", "{dir}: {count} fil", "{dir}: {count} filer"),
            }),
        new TestCatalogFile(
            "Sundew.GetText.Tests/Catalogs/fr.mo",
            "fr",
            French,
            new[]
            {
                T("Open", "Ouvrir"),
                C("Menu", "Open", "Ouvrir (menu)"),
                T("Save", "Enregistrer"),
                T("Close", "Fermer"),
                P("{0} file", "{0} files", "{0} fichier", "{0} fichiers"),
                CP("Disk", "{0} file", "{0} files", "{0} fichier sur le disque", "{0} fichiers sur le disque"),
                P("One file", "{0} files", "Un fichier", "{0} fichiers"),
                P("{0} has one file", "{0} has {1} files", "{0} a un fichier", "{0} a {1} fichiers"),
                T("Signed in as {0}", "Connecté en tant que {0}"),
                T("Balance: {0:N2}", "Solde : {0:N2}"),
                T("Hello {0}", "Bonjour {0}"),
                T("Status: {0}", "Statut : {0}"),
                C("Status", "Idle", "Inactif"),
                C("Status", "In progress", "En cours"),
                P("{count} file", "{count} files", "{count} fichier", "{count} fichiers"),
                CP("Disk", "{count} file", "{count} files", "{count} fichier sur le disque", "{count} fichiers sur le disque"),
                P("{name} has one file", "{name} has {count} files", "{name} a un fichier", "{name} a {count} fichiers"),
                T("Signed in as {name}", "Connecté en tant que {name}"),
                T("Signed in as {user}", "Connecté en tant que {user}"),
                T("Balance: {0}", "Solde : {0}"),
                T("Hello {day}", "Bonjour {day}"),
                T("Status: {status}", "Statut : {status}"),
            }),
        new TestCatalogFile(
            "Sundew.GetText.Tests/Catalogs/de.mo",
            "de",
            TwoForms,
            new[]
            {
                T("Open", "Öffnen"),
                C("Menu", "Open", "Öffnen (Menü)"),
                P("{0} file", "{0} files", "{0} Datei", "{0} Dateien"),
                T("Balance: {0:N2}", "Kontostand: {0:N2}"),
                T("Hello {0}", "Hallo {0}"),
                C("Status", "In progress", "In Bearbeitung"),
                P("{count} file", "{count} files", "{count} Datei", "{count} Dateien"),
                T("Balance: {0}", "Kontostand: {0}"),
            }),
        new TestCatalogFile(
            "Sundew.GetText.Tests/Catalogs/ru.mo",
            "ru",
            Russian,
            new[]
            {
                T("Open", "Открыть"),
                P("{0} file", "{0} files", "{0} файл", "{0} файла", "{0} файлов"),
                CP("Disk", "{0} file", "{0} files", "{0} файл на диске", "{0} файла на диске", "{0} файлов на диске"),
                C("Status", "In progress", "В процессе"),
                P("{count} file", "{count} files", "{count} файл", "{count} файла", "{count} файлов"),
                CP("Disk", "{count} file", "{count} files", "{count} файл на диске", "{count} файла на диске", "{count} файлов на диске"),
                CP("Disk", "{disk} file", "{disk} files", "{disk} файл на диске", "{disk} файла на диске", "{disk} файлов на диске"),
            }),
        new TestCatalogFile(
            "Sundew.GetText.Tests/Sources/Catalogs/Locales/da/Messages.mo",
            "da",
            TwoForms,
            new[] { T("Open", "Åbn (Messages)") }),
        new TestCatalogFile(
            "Sundew.GetText.Tests/Sources/Catalogs/Gnu/fr_CA/LC_MESSAGES/Messages.mo",
            "fr_CA",
            French,
            new[] { T("Open", "Ouvrir (Messages, fr-CA)") }),
        new TestCatalogFile(
            "Sundew.GetText.Development.SampleLibrary/Catalogs/da.mo",
            "da",
            TwoForms,
            new[]
            {
                T("Open", "Åbn fil"),
                C("Connection", "Not connected", "Ikke forbundet"),
                C("Connection", "Connected", "Forbundet"),
                P("{count} file selected", "{count} files selected", "{count} fil valgt", "{count} filer valgt"),
                T("Connection: {connection}", "Forbindelse: {connection}"),
            }),
        new TestCatalogFile(
            "Sundew.GetText.Development.SampleLibrary/Catalogs/fr.mo",
            "fr",
            French,
            new[]
            {
                T("Open", "Ouvrir le fichier"),
                C("Connection", "Not connected", "Non connecté"),
                C("Connection", "Connected", "Connecté"),
                P("{count} file selected", "{count} files selected", "{count} fichier sélectionné", "{count} fichiers sélectionnés"),
                T("Connection: {connection}", "Connexion : {connection}"),
            }),
        new TestCatalogFile(
            "Sundew.GetText.Development.SampleLibrary/Catalogs/de.mo",
            "de",
            TwoForms,
            new[]
            {
                T("Open", "Datei öffnen"),
                C("Connection", "Not connected", "Nicht verbunden"),
                C("Connection", "Connected", "Verbunden"),
            }),
        new TestCatalogFile(
            "Sundew.GetText.Development.SampleLibrary/Catalogs/ru.mo",
            "ru",
            Russian,
            new[]
            {
                T("Open", "Открыть файл"),
                P("{count} file selected", "{count} files selected", "{count} файл выбран", "{count} файла выбрано", "{count} файлов выбрано"),
            }),
        new TestCatalogFile(
            "Sundew.GetText.Development.SampleLibrary/Catalogs/br.mo",
            "br",
            LibraryBreton,
            new[]
            {
                T("Open", "Digeriñ ar restr"),
                P("{count} file selected", "{count} files selected", "lib-one:{count}", "lib-two:{count}", "lib-other:{count}"),
            }),
    };

    private static KeyValuePair<string, string[]> T(string text, string translation)
    {
        return new KeyValuePair<string, string[]>(text, new[] { translation });
    }

    private static KeyValuePair<string, string[]> C(string context, string text, string translation)
    {
        return new KeyValuePair<string, string[]>(context + Catalog.CONTEXTGLUE + text, new[] { translation });
    }

    private static KeyValuePair<string, string[]> P(string text, string pluralText, params string[] translations)
    {
        return new KeyValuePair<string, string[]>(text + "\0" + pluralText, translations);
    }

    private static KeyValuePair<string, string[]> CP(string context, string text, string pluralText, params string[] translations)
    {
        return new KeyValuePair<string, string[]>(context + Catalog.CONTEXTGLUE + text + "\0" + pluralText, translations);
    }
}
