// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PoLoader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Loaders;

using System;
using System.IO;
using Sundew.GetText.Plural;

/// <summary>
/// A catalog loader that loads data from files in the GNU/Gettext PO file format, with the same result as a <see cref="MoLoader"/> for the MO
/// file that GNU gettext's msgfmt compiles from the file.
/// </summary>
/// <remarks>
/// Fuzzy entries, obsolete entries and entries without a translation are left out. A file msgfmt refuses, such as one with a string
/// without a closing quote, an entry that is there twice, a msgid that ends with a line break and a msgstr that does not, or a byte order mark,
/// throws <see cref="CatalogLoadingException"/> with the number of the line. What only msgfmt -c checks, such as the placeholders of the
/// translations, is not checked. A charset that msgfmt knows only by another name, such as windows-1251 for CP1251, is accepted.
/// </remarks>
public sealed class PoLoader : ILoader
{
    private readonly Stream? stream;
    private readonly string? filePath;
    private readonly byte[]? content;

    /// <summary>
    /// Initializes a new instance of the <see cref="PoLoader"/> class that loads a PO file.
    /// </summary>
    /// <param name="filePath">The path of the PO file.</param>
    /// <param name="pluralRuleGenerator">The generator that creates the plural rule for a catalog without a valid Plural-Forms header.</param>
    public PoLoader(string filePath, IPluralRuleGenerator pluralRuleGenerator)
    {
        this.filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
        this.PluralRuleGenerator = pluralRuleGenerator ?? throw new ArgumentNullException(nameof(pluralRuleGenerator));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PoLoader"/> class that loads a PO file.
    /// </summary>
    /// <param name="filePath">The path of the PO file.</param>
    public PoLoader(string filePath)
        : this(filePath, new DefaultPluralRuleGenerator())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PoLoader"/> class that loads a PO file from a stream.
    /// </summary>
    /// <param name="poStream">The stream that contains the PO file, which is read to its end and not closed.</param>
    /// <param name="pluralRuleGenerator">The generator that creates the plural rule for a catalog without a valid Plural-Forms header.</param>
    public PoLoader(Stream poStream, IPluralRuleGenerator pluralRuleGenerator)
    {
        this.stream = poStream ?? throw new ArgumentNullException(nameof(poStream));
        this.PluralRuleGenerator = pluralRuleGenerator ?? throw new ArgumentNullException(nameof(pluralRuleGenerator));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PoLoader"/> class that loads a PO file from a stream.
    /// </summary>
    /// <param name="poStream">The stream that contains the PO file, which is read to its end and not closed.</param>
    public PoLoader(Stream poStream)
        : this(poStream, new DefaultPluralRuleGenerator())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PoLoader"/> class that loads a PO file that was already read.
    /// </summary>
    /// <param name="content">The bytes of the PO file.</param>
    /// <param name="filePath">The path of the file, or another name for it, for error messages.</param>
    internal PoLoader(byte[] content, string filePath)
        : this(filePath)
    {
        this.content = content;
    }

    /// <summary>
    /// Gets the plural rule generator for catalogs without a Plural-Forms header (or with a malformed one).
    /// </summary>
    /// <remarks>
    /// The Plural-Forms header of a catalog always decides its plural rule; the generator is only the fallback.
    /// </remarks>
    public IPluralRuleGenerator PluralRuleGenerator { get; }

    /// <summary>
    /// Loads translations to the specified catalog.
    /// </summary>
    /// <param name="catalog">A catalog instance to load translations to.</param>
    /// <exception cref="CatalogLoadingException">The file is malformed or its charset is not supported.</exception>
    public void Load(Catalog catalog)
    {
        if (catalog is null)
        {
            throw new ArgumentNullException(nameof(catalog));
        }

        var bytes = this.content ?? (this.stream is null ? ReadFile(this.filePath!) : ReadStream(this.stream));
        CatalogFiller.Fill(catalog, PoFileParser.Parse(bytes, this.filePath), this.PluralRuleGenerator);
    }

    /// <summary>
    /// Reads a PO file that an editor may have open.
    /// </summary>
    /// <param name="filePath">The path of the file.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] ReadFile(string filePath)
    {
        using var file = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return ReadStream(file);
    }

    /// <summary>
    /// Reads a stream to its end.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] ReadStream(Stream stream)
    {
        using var content = new MemoryStream();
        stream.CopyTo(content);
        return content.ToArray();
    }
}
