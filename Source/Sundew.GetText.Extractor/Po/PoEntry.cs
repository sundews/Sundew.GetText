// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PoEntry.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Po;

using System;
using System.Collections.Generic;

/// <summary>
/// One entry of a PO or POT file: its comments, flags, previous fields, keys and translations, as GNU gettext keeps them.
/// </summary>
/// <remarks>
/// Uses only APIs of netstandard2.1 and no package, so the core can link the PO model when it loads .po files at run time (decision 11).
/// </remarks>
internal sealed class PoEntry
{
    /// <summary>The flag that marks a translation as needing review.</summary>
    public const string FuzzyFlag = "fuzzy";

    /// <summary>
    /// Initializes a new instance of the <see cref="PoEntry"/> class.
    /// </summary>
    /// <param name="context">The msgctxt, or <see langword="null"/>.</param>
    /// <param name="id">The msgid.</param>
    /// <param name="idPlural">The msgid_plural, or <see langword="null"/>.</param>
    public PoEntry(string? context, string id, string? idPlural)
    {
        this.Context = context;
        this.Id = id;
        this.IdPlural = idPlural;
    }

    /// <summary>
    /// Gets the translator comments (<c>#</c>): the text after <c>#</c> with one leading space removed; empty for a bare <c>#</c>.
    /// </summary>
    public List<string> TranslatorComments { get; } = new List<string>();

    /// <summary>
    /// Gets the extracted comments (<c>#.</c>): the text after <c>#.</c> with one leading space removed.
    /// </summary>
    public List<string> ExtractedComments { get; } = new List<string>();

    /// <summary>
    /// Gets the references (<c>#:</c>), such as <c>../Views/TextsView.xaml:12</c>.
    /// </summary>
    public List<string> References { get; } = new List<string>();

    /// <summary>
    /// Gets the flags (<c>#,</c>), such as <c>fuzzy</c> and <c>python-brace-format</c>.
    /// </summary>
    public List<string> Flags { get; } = new List<string>();

    /// <summary>
    /// Gets or sets the previous msgctxt (<c>#| msgctxt</c>), or <see langword="null"/>.
    /// </summary>
    public string? PreviousContext { get; set; }

    /// <summary>
    /// Gets or sets the previous msgid (<c>#| msgid</c>), or <see langword="null"/>.
    /// </summary>
    public string? PreviousId { get; set; }

    /// <summary>
    /// Gets or sets the previous msgid_plural (<c>#| msgid_plural</c>), or <see langword="null"/>.
    /// </summary>
    public string? PreviousIdPlural { get; set; }

    /// <summary>
    /// Gets or sets the msgctxt, or <see langword="null"/> when the entry has none (which differs from an empty one).
    /// </summary>
    public string? Context { get; set; }

    /// <summary>
    /// Gets or sets the msgid.
    /// </summary>
    public string Id { get; set; }

    /// <summary>
    /// Gets or sets the msgid_plural, or <see langword="null"/>.
    /// </summary>
    public string? IdPlural { get; set; }

    /// <summary>
    /// Gets the translations: the msgstr, or msgstr[0] to msgstr[n-1] of a plural entry.
    /// </summary>
    public List<string> Translations { get; } = new List<string>();

    /// <summary>
    /// Gets or sets a value indicating whether the entry is obsolete (<c>#~</c>).
    /// </summary>
    public bool IsObsolete { get; set; }

    /// <summary>
    /// Gets or sets the 1-based line the entry starts on in the file it was read from; 0 for an entry built in code.
    /// </summary>
    public int Line { get; set; }

    /// <summary>
    /// Gets a value indicating whether the entry is the header (msgid "" without msgctxt).
    /// </summary>
    public bool IsHeader => this.Context is null && this.Id.Length == 0 && !this.IsObsolete;

    /// <summary>
    /// Gets a value indicating whether the entry is fuzzy.
    /// </summary>
    public bool IsFuzzy => this.Flags.Contains(FuzzyFlag);

    /// <summary>
    /// Gets a value indicating whether the entry is a plural entry.
    /// </summary>
    public bool IsPlural => this.IdPlural != null;

    /// <summary>
    /// Gets the key of the entry: msgctxt and msgid.
    /// </summary>
    public PoKey Key => new PoKey(this.Context, this.Id);

    /// <summary>
    /// Gets a value indicating whether every translation is filled.
    /// </summary>
    public bool IsTranslated
    {
        get
        {
            if (this.Translations.Count == 0)
            {
                return false;
            }

            foreach (var translation in this.Translations)
            {
                if (translation.Length == 0)
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>
    /// Sets or clears the fuzzy flag.
    /// </summary>
    /// <param name="isFuzzy">Whether the entry is fuzzy.</param>
    public void SetFuzzy(bool isFuzzy)
    {
        if (isFuzzy)
        {
            if (!this.IsFuzzy)
            {
                this.Flags.Insert(0, FuzzyFlag);
            }

            return;
        }

        this.Flags.RemoveAll(x => string.Equals(x, FuzzyFlag, StringComparison.Ordinal));
    }

    /// <summary>
    /// Creates a copy of the entry.
    /// </summary>
    /// <returns>The copy.</returns>
    public PoEntry Clone()
    {
        var clone = new PoEntry(this.Context, this.Id, this.IdPlural)
        {
            PreviousContext = this.PreviousContext,
            PreviousId = this.PreviousId,
            PreviousIdPlural = this.PreviousIdPlural,
            IsObsolete = this.IsObsolete,
            Line = this.Line,
        };
        clone.TranslatorComments.AddRange(this.TranslatorComments);
        clone.ExtractedComments.AddRange(this.ExtractedComments);
        clone.References.AddRange(this.References);
        clone.Flags.AddRange(this.Flags);
        clone.Translations.AddRange(this.Translations);
        return clone;
    }
}
