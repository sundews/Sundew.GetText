// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestCatalogs.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Infrastructure;

using System;
using Sundew.GetText.Tests.Infrastructure;

/// <summary>
/// The Danish and German texts of the compiled test views, registered for the test assembly's domain, which their avares:// URI names.
/// </summary>
public static class TestCatalogs
{
    public const string TestDomain = "Sundew.GetText.Avalonia.Tests";

    /// <summary>
    /// Registers the catalogs of the test domain.
    /// </summary>
    /// <returns>The registration, which removes them when disposed.</returns>
    public static IDisposable Register()
    {
        return LocalizationManager.RegisterCatalogs(TestDomain, new DictionaryCatalogSource()
            .Add("da", "Open", "Åbn")
            .AddParticular("da", "Menu", "Open", "Åbn...")
            .Add("da", "Signed in as", "Logget ind som")
            .Add("da", "Save", "Gem")
            .Add("da", "Search", "Søg")
            .Add("da", "Cancel", "Annuller")
            .Add("da", "Signed in as {0}", "Logget ind som {0}")
            .Add("da", "{0} has {1:N2}", "{0} har {1:N2}")
            .Add("da", "{Done} of {Total} files", "{Total} filer, {Done} færdige")
            .Add("da", "{Who} has {Count} files", "{Count} filer tilhører {Who}")
            .Add("da", "{UserName} has {FileCount} files", "{UserName} har {FileCount} filer")
            .Add("da", "{Who} signed in", "{Who} er logget ind")
            .AddParticular("da", "JobState", "In progress", "I gang")
            .AddParticular("da", "Short", "In progress", "Igang")
            .Add("da", "Status: {0}", "Status: {0}")
            .Add("da", "Carol", "Karoline")
            .Add("da", "{0} file", "{0} fil", "{0} filer")
            .AddParticular("da", "Disk", "{0} file", "{0} diskfil", "{0} diskfiler")
            .Add("da", "{Done} of {Total} file", "{Done} af {Total} fil", "{Done} af {Total} filer")
            .Add("da", "{FileCount} file", "{FileCount} fil", "{FileCount} filer")
            .Add("da", "Row {0}", "Række {0}")
            .Add("da", "Unnamed", "Unavngivet")
            .Add("da", "No files yet", "Ingen filer endnu")
            .Add("da", "{Tag} files", "{Tag} filer")
            .Add("da", "{0} files", "{0} filer")
            .Add("da", "{0}: {1}", "{1}: {0}")
            .Add("de", "Open", "Öffnen")
            .Add("de", "Save", "Speichern"));
    }
}
