// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DeltaImporter.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Delta;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Sundew.GetText.Extractor.Po;
using Sundew.GetText.Extractor.Stats;

/// <summary>
/// <c>sgx import</c>: brings a translated delta back into its .po by (msgctxt, msgid) with a three-way check of the
/// exported state (manifest, else <c>#. sgx-base</c>), the delta and the target. The order of the steps comes from an early version and
/// the eight attacks that broke it (DeltaAttackTest):
/// <list type="number">
/// <item>the whole delta is refused when its language, or the .po its manifest names, is not the target's;</item>
/// <item>an entry the translator did not touch is skipped before any check, so a second delta from the same base never raises a false
/// conflict;</item>
/// <item>an entry whose key was not exported (an edited msgid), occurs twice, is no longer in the target, or whose msgid_plural or form
/// count does not fit, is rejected to the rejects file, never attached to a similar entry;</item>
/// <item>an entry the target already holds is <c>same</c> (a re-import changes nothing);</item>
/// <item>an entry whose target changed since export is a conflict; without any exported state only an empty target is filled;</item>
/// <item>the rest is imported, fuzzy when the plural forms do not fit, a form is empty, the placeholder check fails, it is still fuzzy in
/// the delta, or the delta is machine-translated.</item>
/// </list>
/// </summary>
internal static class DeltaImporter
{
    private static readonly string[] HeaderFieldsFromDelta = { "Last-Translator", "Language-Team", "PO-Revision-Date" };
    private static readonly Regex PoDate = new Regex("^(?<date>[0-9]{4}-[0-9]{2}-[0-9]{2} [0-9]{2}:[0-9]{2})(?<sign>[+-])(?<hours>[0-9]{2})(?<minutes>[0-9]{2})$", RegexOptions.CultureInvariant);

    /// <summary>
    /// Imports a delta into a .po, changing the .po in place unless the delta is refused.
    /// </summary>
    /// <param name="target">The .po.</param>
    /// <param name="targetPath">The path of the .po, for the manifest check and messages.</param>
    /// <param name="delta">The delta, read with duplicate keys allowed.</param>
    /// <param name="manifest">The manifest, or <see langword="null"/> when there is none.</param>
    /// <param name="machineTranslated">Whether every imported entry stays fuzzy (<c>--machine-translated</c>).</param>
    /// <returns>The result.</returns>
    public static DeltaImportResult Import(PoFile target, string targetPath, PoFile delta, DeltaManifest? manifest, bool machineTranslated)
    {
        var targetName = Path.GetFileName(targetPath);
        var refusal = Check(target, targetName, delta, manifest);
        if (refusal != null)
        {
            return DeltaImportResult.Refuse(refusal);
        }

        var deltaHeader = delta.HeaderFields;
        var targetHeader = target.HeaderFields;
        machineTranslated |= string.Equals(deltaHeader.Get(DeltaExporter.MachineTranslatedField)?.Trim(), "yes", StringComparison.OrdinalIgnoreCase);
        var targetPluralForms = targetHeader.Get("Plural-Forms");
        var pluralCount = CatalogStatistics.GetPluralCount(targetPluralForms);
        var strictForms = PluralExpression.GetStrictForms(targetPluralForms, pluralCount);
        var exportedPluralForms = manifest != null ? manifest.PluralForms : deltaHeader.Get("Plural-Forms");
        var pluralFormsChanged = exportedPluralForms != null && targetPluralForms != null && !string.Equals(Compact(exportedPluralForms), Compact(targetPluralForms), StringComparison.Ordinal);

        // Looked up once per delta entry: keyed by the first entry of each key, as PoFile.Find and DeltaManifest.Find give it.
        var targetEntries = new Dictionary<PoKey, PoEntry>();
        foreach (var entry in target.Entries.Where(x => !x.IsObsolete))
        {
            targetEntries.TryAdd(entry.Key, entry);
        }

        var manifestEntries = new Dictionary<PoKey, DeltaManifestEntry>();
        foreach (var entry in manifest?.Entries ?? Enumerable.Empty<DeltaManifestEntry>())
        {
            manifestEntries.TryAdd(entry.Key, entry);
        }

        var context = new EntryContext(target, targetName, manifest, targetEntries, manifestEntries, pluralCount, strictForms, pluralFormsChanged ? exportedPluralForms : null, machineTranslated);

        var active = delta.Entries.Where(x => !x.IsObsolete).ToList();
        var keyCounts = active.GroupBy(x => x.Key).ToDictionary(x => x.Key, x => x.Count());
        var results = new List<ImportedEntry>();
        foreach (var entry in active)
        {
            results.Add(keyCounts[entry.Key] > 1
                ? Reject(entry, "the key occurs " + keyCounts[entry.Key].ToString(CultureInfo.InvariantCulture) + " times in the delta (was a msgid edited?)")
                : ImportEntry(entry, context));
        }

        var headerChanged = results.Any(x => x.IsChange) && TakeHeader(target, delta);
        return new DeltaImportResult(null, results, headerChanged);
    }

    /// <summary>
    /// Describes a key for a message: <c>'msgctxt|msgid'</c> with line breaks written as <c>\n</c>.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>The description.</returns>
    public static string Describe(PoKey key)
    {
        return "'" + Escape(key.ToString()) + "'";
    }

    /// <summary>
    /// Parses a PO header date (<c>2026-12-19 10:00+0000</c>).
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The date, or <see langword="null"/> when the text is not such a date (<c>YEAR-MO-DA HO:MI+ZONE</c>).</returns>
    public static DateTimeOffset? ParsePoDate(string? text)
    {
        var match = text is null ? Match.Empty : PoDate.Match(text.Trim());
        if (!match.Success
            || !DateTime.TryParseExact(match.Groups["date"].Value, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return null;
        }

        var offset = new TimeSpan(int.Parse(match.Groups["hours"].Value, CultureInfo.InvariantCulture), int.Parse(match.Groups["minutes"].Value, CultureInfo.InvariantCulture), 0);
        if (offset > TimeSpan.FromHours(14))
        {
            return null;
        }

        return new DateTimeOffset(date, match.Groups["sign"].Value == "-" ? -offset : offset);
    }

    private static string? Check(PoFile target, string targetName, PoFile delta, DeltaManifest? manifest)
    {
        var targetLanguage = target.HeaderFields.Get("Language");
        var deltaHeader = delta.HeaderFields;
        var deltaLanguage = NullIfEmpty(deltaHeader.Get(DeltaExporter.DeltaOfField)) ?? NullIfEmpty(deltaHeader.Get("Language"));

        // Some tools write an empty Language header and drop unknown fields; then the manifest names the language.
        deltaLanguage ??= manifest?.Language;
        if (!SameLanguage(deltaLanguage, targetLanguage))
        {
            return "the delta is for language '" + deltaLanguage + "', " + targetName + " is '" + targetLanguage + "'";
        }

        if (manifest is null)
        {
            return null;
        }

        if (!SameLanguage(manifest.Language, targetLanguage))
        {
            return "the manifest is for language '" + manifest.Language + "', " + targetName + " is '" + targetLanguage + "'";
        }

        if (!string.Equals(Path.GetFileName(manifest.Po), targetName, StringComparison.OrdinalIgnoreCase))
        {
            return "the manifest names " + manifest.Po + ", not " + targetName;
        }

        var deltaId = NullIfEmpty(deltaHeader.Get(DeltaExporter.DeltaIdField));
        if (deltaId != null && manifest.Id != null && !string.Equals(deltaId.Trim(), manifest.Id, StringComparison.Ordinal))
        {
            return "the manifest belongs to another export (" + DeltaExporter.DeltaIdField + " " + deltaId.Trim() + ", manifest " + manifest.Id
                + "): a later export replaced it; import with the manifest written with this delta, or move the manifest away to import with the"
                + " delta's sgx-base comments";
        }

        var deltaBase = deltaHeader.Get(DeltaExporter.DeltaBaseField);
        if (deltaBase != null && manifest.PotCreationDate != null && !string.Equals(deltaBase.Trim(), manifest.PotCreationDate.Trim(), StringComparison.Ordinal))
        {
            return "the manifest belongs to another export (" + DeltaExporter.DeltaBaseField + " " + deltaBase + ", manifest " + manifest.PotCreationDate + ")";
        }

        return null;
    }

    private static ImportedEntry ImportEntry(PoEntry entry, EntryContext context)
    {
        var exported = context.ManifestEntries.GetValueOrDefault(entry.Key);
        var comment = DeltaExporter.GetBaseComment(entry);
        if (exported != null && comment != null && !string.Equals(comment, exported.Base, StringComparison.Ordinal))
        {
            return Reject(entry, "its sgx-base comment is not the exported entry's (was the comment copied from another entry, or the msgid edited?)");
        }

        var baseHash = exported?.Base ?? comment;
        if (IsUntouched(entry, exported, comment))
        {
            return Result(entry, ImportOutcome.Skipped, null);
        }

        if (context.Manifest != null && exported is null)
        {
            return Reject(entry, GetNotExportedReason(entry, comment, context.Manifest));
        }

        var target = context.TargetEntries.GetValueOrDefault(entry.Key);
        if (target is null)
        {
            return Reject(entry, "it is no longer in " + context.TargetName + " (the source changed since export); translation not kept there");
        }

        if (!string.Equals(entry.IdPlural, target.IdPlural, StringComparison.Ordinal))
        {
            return Reject(entry, "its msgid_plural differs from " + context.TargetName + "'s");
        }

        var formCount = target.IsPlural ? context.PluralCount : 1;
        if (entry.Translations.Count > formCount)
        {
            return Reject(entry, entry.Translations.Count.ToString(CultureInfo.InvariantCulture) + " forms, " + context.TargetName + " has " + formCount.ToString(CultureInfo.InvariantCulture));
        }

        var proposal = Propose(entry, target, formCount, context);
        var targetChanged = baseHash != null ? !string.Equals(DeltaHash.Compute(target), baseHash, StringComparison.Ordinal) : target.Translations.Any(x => x.Length > 0);
        if (target.Translations.SequenceEqual(proposal.Translations, StringComparer.Ordinal) && DeltaHash.IsEffectivelyFuzzy(target) == proposal.IsFuzzy)
        {
            // The target already holds the result. When it is still as exported, the translator's change was undone by a check (a
            // confirmed false friend stays fuzzy): that is reported each time, not taken as a re-import.
            return targetChanged || proposal.Problems.Count == 0
                ? Result(entry, ImportOutcome.Same, null)
                : new ImportedEntry(entry.Key, proposal.Outcome, proposal.Problems, proposal.Note, null);
        }

        var conflict = targetChanged;
        if (conflict)
        {
            var note = context.TargetName + " changed since export: now " + Quote(target) + (DeltaHash.IsEffectivelyFuzzy(target) ? " (fuzzy)" : string.Empty) + ", delta " + Quote(entry);
            return Result(entry, ImportOutcome.Conflict, note);
        }

        target.Translations.Clear();
        target.Translations.AddRange(proposal.Translations);
        if (proposal.IsFuzzy)
        {
            target.SetFuzzy(true);
        }
        else
        {
            target.SetFuzzy(false);
            target.PreviousContext = null;
            target.PreviousId = null;
            target.PreviousIdPlural = null;
        }

        if (entry.TranslatorComments.Count > 0)
        {
            target.TranslatorComments.Clear();
            target.TranslatorComments.AddRange(entry.TranslatorComments);
        }

        return new ImportedEntry(entry.Key, proposal.Outcome, proposal.Problems, proposal.Note, null, true);
    }

    private static string GetNotExportedReason(PoEntry entry, string? comment, DeltaManifest manifest)
    {
        var sameId = manifest.Entries.FirstOrDefault(x => string.Equals(x.Id, entry.Id, StringComparison.Ordinal));
        if (sameId != null)
        {
            return "it was exported with msgctxt " + (sameId.Context is null ? "none" : "'" + Escape(sameId.Context) + "'") + " (was the msgctxt edited?)";
        }

        var sameBase = comment is null ? null : manifest.Entries.FirstOrDefault(x => string.Equals(x.Base, comment, StringComparison.Ordinal));
        if (sameBase != null)
        {
            return "its sgx-base is that of " + Describe(sameBase.Key) + " (was the msgid or msgctxt edited?)";
        }

        return "the manifest has no such entry (was the msgid or msgctxt edited?)";
    }

    private static string? NullIfEmpty(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static bool IsUntouched(PoEntry entry, DeltaManifestEntry? exported, string? comment)
    {
        if (exported != null)
        {
            return entry.Translations.SequenceEqual(exported.Translations, StringComparer.Ordinal) && DeltaHash.IsEffectivelyFuzzy(entry) == exported.Fuzzy;
        }

        if (comment != null)
        {
            return string.Equals(DeltaHash.Compute(entry), comment, StringComparison.Ordinal);
        }

        return entry.Translations.All(x => x.Length == 0);
    }

    private static Proposal Propose(PoEntry entry, PoEntry target, int formCount, EntryContext context)
    {
        var translations = entry.Translations.ToList();
        if (translations.All(x => x.Length == 0))
        {
            var empty = Enumerable.Repeat(string.Empty, target.IsPlural ? formCount : 1).ToList();
            return new Proposal(empty, false, ImportOutcome.Cleared, new List<string>(), "the translator removed the suggestion");
        }

        var problems = new List<string>();
        if (target.IsPlural && translations.Count < formCount)
        {
            problems.Add(translations.Count.ToString(CultureInfo.InvariantCulture) + " of " + formCount.ToString(CultureInfo.InvariantCulture) + " plural forms");
            translations.AddRange(Enumerable.Repeat(string.Empty, formCount - translations.Count));
        }

        if (target.IsPlural && context.ExportedPluralForms != null)
        {
            problems.Add("Plural-Forms changed since export (was '" + context.ExportedPluralForms + "')");
        }

        for (var index = 0; index < translations.Count; index++)
        {
            if (translations[index].Length == 0)
            {
                problems.Add((target.IsPlural ? "msgstr[" + index.ToString(CultureInfo.InvariantCulture) + "]" : "msgstr") + " is empty");
            }
        }

        problems.AddRange(PlaceholderCheck.Check(target, translations, context.StrictForms));
        var stillFuzzy = DeltaHash.IsEffectivelyFuzzy(entry);
        var isFuzzy = (problems.Count > 0 || stillFuzzy || context.MachineTranslated) && translations[0].Length > 0;
        var note = context.MachineTranslated ? "machine-translated" : stillFuzzy ? "still fuzzy in the delta" : null;
        var outcome = translations[0].Length == 0 ? ImportOutcome.Partial : isFuzzy ? ImportOutcome.ImportedFuzzy : ImportOutcome.Imported;
        return new Proposal(translations, isFuzzy, outcome, problems, note);
    }

    private static bool TakeHeader(PoFile target, PoFile delta)
    {
        var deltaHeader = delta.HeaderFields;
        var targetHeader = target.HeaderFields;
        var deltaDate = ParsePoDate(deltaHeader.Get("PO-Revision-Date"));
        var targetDate = ParsePoDate(targetHeader.Get("PO-Revision-Date"));
        if (deltaDate is null || (targetDate != null && deltaDate <= targetDate))
        {
            return false;
        }

        var changed = false;
        foreach (var field in HeaderFieldsFromDelta)
        {
            var value = deltaHeader.Get(field);
            if (value != null && !string.Equals(value, targetHeader.Get(field), StringComparison.Ordinal))
            {
                targetHeader.Set(field, value);
                changed = true;
            }
        }

        return changed;
    }

    private static ImportedEntry Reject(PoEntry entry, string reason)
    {
        var rejected = entry.Clone();
        rejected.TranslatorComments.Insert(0, "sgx: rejected: " + reason);
        return new ImportedEntry(entry.Key, ImportOutcome.Rejected, new List<string>(), reason, rejected);
    }

    private static ImportedEntry Result(PoEntry entry, ImportOutcome outcome, string? note)
    {
        return new ImportedEntry(entry.Key, outcome, new List<string>(), note, null);
    }

    private static bool SameLanguage(string? a, string? b)
    {
        return string.Equals(NormalizeLanguage(a), NormalizeLanguage(b), StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeLanguage(string? language)
    {
        return (language ?? string.Empty).Trim().Replace('-', '_');
    }

    private static string Compact(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            if (!char.IsWhiteSpace(character))
            {
                builder.Append(character);
            }
        }

        return builder.ToString().TrimEnd(';');
    }

    private static string Quote(PoEntry entry)
    {
        return "\"" + Escape(string.Join(" | ", entry.Translations)) + "\"";
    }

    private static string Escape(string text)
    {
        // Control characters and line separators are written as escapes, so a msgid with a bell or an escape sequence cannot ring or
        // move the cursor of the console that shows it.
        var builder = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            switch (character)
            {
                case '\a':
                    builder.Append("\\a");
                    break;
                case '\b':
                    builder.Append("\\b");
                    break;
                case '\t':
                    builder.Append("\\t");
                    break;
                case '\n':
                    builder.Append("\\n");
                    break;
                case '\v':
                    builder.Append("\\v");
                    break;
                case '\f':
                    builder.Append("\\f");
                    break;
                case '\r':
                    builder.Append("\\r");
                    break;
                default:
                    if (char.IsControl(character) || character is '\u2028' or '\u2029')
                    {
                        builder.Append("\\u").Append(((int)character).ToString("X4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        builder.Append(character);
                    }

                    break;
            }
        }

        return builder.ToString();
    }

    private sealed record Proposal(List<string> Translations, bool IsFuzzy, ImportOutcome Outcome, List<string> Problems, string? Note);

    private sealed record EntryContext(PoFile Target, string TargetName, DeltaManifest? Manifest, Dictionary<PoKey, PoEntry> TargetEntries, Dictionary<PoKey, DeltaManifestEntry> ManifestEntries, int PluralCount, bool[] StrictForms, string? ExportedPluralForms, bool MachineTranslated);
}
