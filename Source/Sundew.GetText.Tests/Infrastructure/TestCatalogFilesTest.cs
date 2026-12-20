// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestCatalogFilesTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Infrastructure;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using AwesomeAssertions;
using Sundew.GetText.Development.SampleLibrary;
using TUnit.Core;

/// <summary>
/// Guards the catalogs against <see cref="TestCatalogData"/> (design 8.1, decision 29 of the design): the committed MO files of this test project
/// byte for byte, and the MO files the build compiles from the .po files of Sundew.GetText.Development.SampleLibrary entry for entry.
/// </summary>
public class TestCatalogFilesTest
{
    private const string SampleLibraryFolder = "Sundew.GetText.Development.SampleLibrary/";

    /// <summary>
    /// Gets the Source folder of the repository, recorded at build time.
    /// </summary>
    public static string SourceDirectory { get; } = Path.GetFullPath(
        typeof(TestCatalogFilesTest).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(x => x.Key == "SourceDirectory").Value!);

    /// <summary>
    /// Gets the catalogs that are committed as MO files written from <see cref="TestCatalogData"/>.
    /// </summary>
    public static IEnumerable<TestCatalogFile> CommittedFiles => TestCatalogData.Files.Where(x => !x.Path.StartsWith(SampleLibraryFolder, StringComparison.Ordinal));

    /// <summary>
    /// Gets the catalogs of Sundew.GetText.Development.SampleLibrary, which the build compiles from its .po files.
    /// </summary>
    public static IEnumerable<TestCatalogFile> SampleLibraryFiles => TestCatalogData.Files.Where(x => x.Path.StartsWith(SampleLibraryFolder, StringComparison.Ordinal));

    [Test]
    public void CommittedCatalogs_When_ComparedToTheData_Then_TheyAreEqual()
    {
        foreach (var file in CommittedFiles)
        {
            var path = Path.Combine(SourceDirectory, file.Path);
            File.Exists(path).Should().BeTrue($"{file.Path} is committed; run {nameof(this.WriteCatalogs)} to write it");
            File.ReadAllBytes(path).Should().Equal(file.ToMo(), $"{file.Path} must match {nameof(TestCatalogData)}; run {nameof(this.WriteCatalogs)} after changing the data");
        }
    }

    [Test]
    public void SampleLibraryCatalogs_When_CompiledByTheBuild_Then_TheyHoldTheData()
    {
        var assembly = typeof(FileDialog).Assembly;
        SampleLibraryFiles.Should().HaveCount(5);
        foreach (var file in SampleLibraryFiles)
        {
            var resourceName = "Sundew.GetText.Catalogs/" + file.Path.Substring(SampleLibraryFolder.Length);
            using var stream = assembly.GetManifestResourceStream(resourceName);
            stream.Should().NotBeNull($"the build compiles {file.Path.Replace(".mo", ".po")} and embeds it as {resourceName}");

            var (headers, entries) = ReadMo(stream!);

            ShouldHoldEntries(
                entries,
                file.Entries.ToDictionary(x => x.Key, x => x.Value),
                $"{file.Path.Replace(".mo", ".po")} must hold the entries of {nameof(TestCatalogData)}; its untranslated entries are left out by msgfmt");
            headers.Should().Contain("Language", file.Language);
            headers.Should().Contain("Plural-Forms", file.PluralForms);
        }
    }

    [Test]
    public void EntryComparison_When_PluralFormsAreSwapped_Then_ItFails()
    {
        var expected = new Dictionary<string, string[]> { ["file\0files"] = ["fil", "filer"] };
        var swapped = new Dictionary<string, string[]> { ["file\0files"] = ["filer", "fil"] };

        var act = () => ShouldHoldEntries(swapped, expected, "the plural forms are in order");

        act.Should().Throw<Exception>();
    }

    [Test]
    public void AotTesterPoFile_When_ComparedToTheData_Then_ItHasTheSamePluralForms()
    {
        var path = Path.Combine(SourceDirectory, "Sundew.GetText.Development.AotTester/Catalogs/br.po");

        var text = File.ReadAllText(path);

        text.Should().Contain("\"Plural-Forms: " + TestCatalogData.AotTesterBreton + "\\n\"");
    }

    [Test]
    [Explicit]
    public void WriteCatalogs()
    {
        foreach (var file in CommittedFiles)
        {
            var path = Path.Combine(SourceDirectory, file.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, file.ToMo());
            Console.WriteLine("Wrote " + path);
        }
    }

    /// <summary>
    /// Compares the entries of a catalog key by key, with the forms of each entry in order: msgstr[0] is the singular.
    /// </summary>
    private static void ShouldHoldEntries(Dictionary<string, string[]> actual, Dictionary<string, string[]> expected, string because)
    {
        actual.Should().BeEquivalentTo(expected, options => options.WithStrictOrdering(), because);
    }

    /// <summary>
    /// Reads a little-endian UTF-8 MO file as written by msgfmt: the headers, and every other entry by its whole key (msgctxt + EOT + msgid, with
    /// "\0" + msgid_plural for a plural), as <see cref="TestCatalogFile.Entries"/> has them.
    /// </summary>
    private static (Dictionary<string, string> Headers, Dictionary<string, string[]> Entries) ReadMo(Stream stream)
    {
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        var bytes = memory.ToArray();
        BitConverter.ToUInt32(bytes, 0).Should().Be(0x950412de, "msgfmt writes little-endian MO files here");
        var count = BitConverter.ToInt32(bytes, 8);
        var originals = BitConverter.ToInt32(bytes, 12);
        var translations = BitConverter.ToInt32(bytes, 16);
        string Read(int table, int index)
        {
            var length = BitConverter.ToInt32(bytes, table + (index * 8));
            var offset = BitConverter.ToInt32(bytes, table + (index * 8) + 4);
            return Encoding.UTF8.GetString(bytes, offset, length);
        }

        var headers = new Dictionary<string, string>();
        var entries = new Dictionary<string, string[]>();
        for (var i = 0; i < count; i++)
        {
            var key = Read(originals, i);
            var value = Read(translations, i);
            if (key.Length == 0)
            {
                foreach (var line in value.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                {
                    var colon = line.IndexOf(':', StringComparison.Ordinal);
                    headers[line.Substring(0, colon)] = line.Substring(colon + 1).Trim();
                }

                continue;
            }

            entries[key] = value.Split('\0');
        }

        return (headers, entries);
    }
}
