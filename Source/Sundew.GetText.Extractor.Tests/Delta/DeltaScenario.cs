// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DeltaScenario.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.Delta;

using System.Linq;
using Sundew.GetText.Extractor.Delta;
using Sundew.GetText.Extractor.Po;

/// <summary>
/// The .po of the delta tests: a Danish catalog after <c>sgx update</c>, with the cases of the delta rules and the eight attacks of DeltaAttackTest, and the
/// steps of a translator's round trip, all in memory with sgx's writer and reader.
/// </summary>
internal static class DeltaScenario
{
    /// <summary>The header of the Danish .po.</summary>
    public const string Header = "msgid \"\"\nmsgstr \"\"\n\"Project-Id-Version: App\\n\"\n\"POT-Creation-Date: 2026-12-19 10:00+0000\\n\"\n\"PO-Revision-Date: 2026-12-19 10:00+0000\\n\"\n\"Last-Translator: Base <base@example.com>\\n\"\n\"Language-Team: Danish\\n\"\n\"Language: da\\n\"\n\"MIME-Version: 1.0\\n\"\n\"Content-Type: text/plain; charset=UTF-8\\n\"\n\"Content-Transfer-Encoding: 8bit\\n\"\n\"Plural-Forms: nplurals=2; plural=(n != 1);\\n\"\n";

    /// <summary>The entries: translated, fuzzy guesses (a reworded text, a false friend, a placeholder rename, a context change), untranslated
    /// texts and a plural, and an obsolete entry.</summary>
    public const string Entries = """

        #: ../Main.cs:1
        msgid "Open"
        msgstr "Åbn"

        #: ../Main.cs:2
        #, fuzzy
        #| msgid "Could not connect to the server."
        msgid "Could not reach the server."
        msgstr "Kunne ikke oprette forbindelse til serveren."

        #: ../Main.cs:3
        msgid "Save the current document"
        msgstr ""

        #: ../Main.cs:4
        #, python-brace-format
        msgid "{count} file"
        msgid_plural "{count} files"
        msgstr[0] ""
        msgstr[1] ""

        #: ../Main.cs:5
        #, fuzzy
        #| msgid "Last synced {time}"
        msgid "Pause sync"
        msgstr "Senest synkroniseret {time}"

        #: ../Main.cs:6
        #, fuzzy, python-brace-format
        #| msgid "{user} was removed"
        msgid "{file} was removed"
        msgstr "Brugeren {file} blev fjernet"

        #: ../Main.cs:7
        #, fuzzy
        #| msgctxt "button"
        #| msgid "Close"
        msgctxt "toolbar"
        msgid "Close"
        msgstr "Luk"

        #: ../Main.cs:8
        #, python-brace-format
        msgid "Exported {count} rows"
        msgstr ""

        #~ msgid "Old"
        #~ msgstr "Gammel"

        """;

    /// <summary>
    /// Reads the Danish .po.
    /// </summary>
    /// <returns>The file.</returns>
    public static PoFile ReadPo()
    {
        return PoReader.Read(Text());
    }

    /// <summary>
    /// Gets the text of the Danish .po as sgx's writer lays it out.
    /// </summary>
    /// <returns>The text.</returns>
    public static string Text()
    {
        return PoWriter.Write(PoReader.Read(Header + Entries));
    }

    /// <summary>
    /// Exports the delta of a .po, as the files a translator gets: the delta written and read back.
    /// </summary>
    /// <param name="po">The .po.</param>
    /// <returns>The delta file and the manifest.</returns>
    public static (PoFile Delta, DeltaManifest Manifest) Export(PoFile po)
    {
        var export = DeltaExporter.Export(po, "da.po")!;
        return (Reread(export.Delta), DeltaManifest.Read("da.delta.json", export.Manifest.ToBytes()));
    }

    /// <summary>
    /// Writes a file with sgx's writer and reads it back, allowing duplicate keys as import does.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <returns>The file read back.</returns>
    public static PoFile Reread(PoFile file)
    {
        return PoReader.Read(PoWriter.Write(file), true);
    }

    /// <summary>
    /// Translates an entry as a translation tool does: the forms set, and unless it stays fuzzy, the fuzzy flag and the previous fields
    /// removed.
    /// </summary>
    /// <param name="delta">The delta.</param>
    /// <param name="id">The msgid.</param>
    /// <param name="forms">The translations.</param>
    /// <returns>The same delta, for chaining.</returns>
    public static PoFile Translate(this PoFile delta, string id, params string[] forms)
    {
        return Translate(delta, null, id, false, forms);
    }

    /// <summary>
    /// Translates an entry as a translation tool does.
    /// </summary>
    /// <param name="delta">The delta.</param>
    /// <param name="context">The msgctxt.</param>
    /// <param name="id">The msgid.</param>
    /// <param name="keepFuzzy">Whether the translator leaves the entry fuzzy.</param>
    /// <param name="forms">The translations.</param>
    /// <returns>The same delta, for chaining.</returns>
    public static PoFile Translate(this PoFile delta, string? context, string id, bool keepFuzzy, params string[] forms)
    {
        var entry = delta.Entries.Single(x => x.Context == context && x.Id == id);
        entry.Translations.Clear();
        entry.Translations.AddRange(forms);
        if (!keepFuzzy)
        {
            entry.SetFuzzy(false);
            entry.PreviousContext = null;
            entry.PreviousId = null;
            entry.PreviousIdPlural = null;
        }

        return delta;
    }

    /// <summary>
    /// Removes every <c>#.</c> comment, as some translation tools do.
    /// </summary>
    /// <param name="delta">The delta.</param>
    /// <returns>The same delta, for chaining.</returns>
    public static PoFile StripExtractedComments(this PoFile delta)
    {
        foreach (var entry in delta.Entries)
        {
            entry.ExtractedComments.Clear();
        }

        return delta;
    }

    /// <summary>
    /// Imports a delta into a copy of a .po.
    /// </summary>
    /// <param name="po">The .po; not changed.</param>
    /// <param name="delta">The delta.</param>
    /// <param name="manifest">The manifest, or <see langword="null"/>.</param>
    /// <param name="machineTranslated">Whether the delta is machine-translated.</param>
    /// <returns>The .po after the import, and the result.</returns>
    public static (PoFile Po, DeltaImportResult Result) Import(PoFile po, PoFile delta, DeltaManifest? manifest, bool machineTranslated = false)
    {
        var target = PoReader.Read(PoWriter.Write(po));
        var result = DeltaImporter.Import(target, "da.po", Reread(delta), manifest, machineTranslated);
        return (target, result);
    }

    /// <summary>
    /// Gets the outcome of a key.
    /// </summary>
    /// <param name="result">The result.</param>
    /// <param name="id">The msgid.</param>
    /// <param name="context">The msgctxt.</param>
    /// <returns>The entry's result.</returns>
    public static ImportedEntry Of(this DeltaImportResult result, string id, string? context = null)
    {
        return result.Entries.Single(x => x.Key == new PoKey(context, id));
    }

    /// <summary>
    /// Gets an active entry of a .po.
    /// </summary>
    /// <param name="po">The .po.</param>
    /// <param name="id">The msgid.</param>
    /// <param name="context">The msgctxt.</param>
    /// <returns>The entry.</returns>
    public static PoEntry Get(this PoFile po, string id, string? context = null)
    {
        return po.Find(new PoKey(context, id))!;
    }
}
