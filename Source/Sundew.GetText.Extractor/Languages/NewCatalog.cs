// --------------------------------------------------------------------------------------------------------------------
// <copyright file="NewCatalog.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Languages;

using System;
using System.Collections.Generic;
using System.Linq;
using Sundew.GetText.Extractor.Po;
using Sundew.GetText.Extractor.Stats;

/// <summary>
/// Creates the first .po of a language from a .pot, as <c>msginit</c> does: the header filled in, the plural entries with the language's
/// number of forms, and no translations. Written with <see cref="PoWriter"/>, it is what msgmerge would write, so <c>sgx update</c> changes nothing.
/// </summary>
internal static class NewCatalog
{
    /// <summary>
    /// Creates the .po.
    /// </summary>
    /// <param name="template">The .pot.</param>
    /// <param name="domain">The domain, which is the project's name when the .pot has none.</param>
    /// <param name="language">The language.</param>
    /// <param name="pluralForms">The <c>Plural-Forms</c>.</param>
    /// <param name="revisionDate">The <c>PO-Revision-Date</c>.</param>
    /// <returns>The .po.</returns>
    public static PoFile Create(PoFile template, string domain, LanguageName language, string pluralForms, string revisionDate)
    {
        // The comments of the .pot's header are about the .pot, such as "edit the sources, not this file".
        var header = new PoEntry(null, string.Empty, null);
        header.TranslatorComments.Add("Translation of " + domain + " into " + language.Name + ".");
        header.TranslatorComments.Add("Fill in the msgstr of each text; sgx update brings in the changes of the sources.");
        header.Translations.Add(PoHeader.Format(CreateFields(template.HeaderFields, template.Header?.Translations.FirstOrDefault(), domain, language, pluralForms, revisionDate)));
        var file = new PoFile(header);
        var pluralCount = CatalogStatistics.GetPluralCount(pluralForms);
        foreach (var entry in template.Entries.Where(x => !x.IsObsolete))
        {
            var added = entry.Clone();
            added.SetFuzzy(false);
            added.PreviousContext = null;
            added.PreviousId = null;
            added.PreviousIdPlural = null;
            added.Translations.Clear();
            added.Translations.AddRange(Enumerable.Repeat(string.Empty, added.IsPlural ? pluralCount : 1));
            file.Entries.Add(added);
        }

        return file;
    }

    private static List<KeyValuePair<string, string>> CreateFields(PoHeader template, string? templateText, string domain, LanguageName language, string pluralForms, string revisionDate)
    {
        // As msgmerge writes a header: gettext's fields in their order, then Plural-Forms among the .pot's other fields, which are kept.
        var project = template.Get("Project-Id-Version");
        var fields = new List<KeyValuePair<string, string>>();
        Add("Project-Id-Version", string.IsNullOrEmpty(project) || project == "PACKAGE VERSION" ? domain : project);
        Add("Report-Msgid-Bugs-To", template.Get("Report-Msgid-Bugs-To"));
        Add("POT-Creation-Date", template.Get("POT-Creation-Date"));
        Add("PO-Revision-Date", revisionDate);
        Add("Last-Translator", "Automatically generated");
        Add("Language-Team", "none");
        Add("Language", language.GettextName);
        Add("MIME-Version", "1.0");
        Add("Content-Type", "text/plain; charset=UTF-8");
        Add("Content-Transfer-Encoding", "8bit");
        foreach (var field in PoHeader.Parse(templateText ?? string.Empty))
        {
            Add(field.Key, IsField(field, "Plural-Forms") ? pluralForms : field.Value);
        }

        Add("Plural-Forms", pluralForms);
        return fields;

        void Add(string name, string? value)
        {
            if (value != null && !fields.Exists(x => IsField(x, name)))
            {
                fields.Add(new KeyValuePair<string, string>(name, value));
            }
        }

        static bool IsField(KeyValuePair<string, string> field, string name) => string.Equals(field.Key, name, StringComparison.OrdinalIgnoreCase);
    }
}
