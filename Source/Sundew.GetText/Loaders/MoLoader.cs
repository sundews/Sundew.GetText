// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MoLoader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Loaders;

using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;

using Sundew.GetText.Plural;

/// <summary>
/// A catalog loader that loads data from files in the GNU/Gettext MO file format.
/// </summary>
public class MoLoader : ILoader
{
    private const string MoFileExtension = ".mo";

    private readonly Stream? moStream;

    private readonly string? filePath;
    private readonly string? domain;
    private readonly string? localeDir;

    /// <summary>
    /// Gets the plural rule generator for catalogs without a Plural-Forms header (or with a malformed one).
    /// </summary>
    /// <remarks>
    /// The Plural-Forms header of a catalog always decides its plural rule; the generator is only the fallback.
    /// </remarks>
    public IPluralRuleGenerator PluralRuleGenerator { get; private set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoLoader"/> class which will try to load a MO file
    /// that will be located in the localeDir using the domain name and catalog's culture info.
    /// </summary>
    /// <param name="domain">The catalog domain name, which is the MO file name without its extension.</param>
    /// <param name="localeDir">The locale directory that contains a folder per locale with the MO files.</param>
    /// <param name="pluralRuleGenerator">The generator that creates the plural rule for a catalog without a valid Plural-Forms header.</param>
    public MoLoader(string domain, string localeDir, IPluralRuleGenerator pluralRuleGenerator)
    {
        this.domain = domain ?? throw new ArgumentNullException(nameof(domain));
        this.localeDir = localeDir ?? throw new ArgumentNullException(nameof(localeDir));
        this.PluralRuleGenerator = pluralRuleGenerator ?? throw new ArgumentNullException(nameof(pluralRuleGenerator));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoLoader"/> class which will try to load a MO file
    /// that will be located in the localeDir using the domain name and catalog's culture info.
    /// </summary>
    /// <param name="domain">The catalog domain name, which is the MO file name without its extension.</param>
    /// <param name="localeDir">The locale directory that contains a folder per locale with the MO files.</param>
    public MoLoader(string domain, string localeDir)
        : this(domain, localeDir, new DefaultPluralRuleGenerator())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoLoader"/> class which will try to load a MO file
    /// from the specified path.
    /// </summary>
    /// <param name="filePath">The path of the MO file.</param>
    /// <param name="pluralRuleGenerator">The generator that creates the plural rule for a catalog without a valid Plural-Forms header.</param>
    public MoLoader(string filePath, IPluralRuleGenerator pluralRuleGenerator)
    {
        this.filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
        this.PluralRuleGenerator = pluralRuleGenerator ?? throw new ArgumentNullException(nameof(pluralRuleGenerator));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoLoader"/> class which will try to load a MO file
    /// from the specified path.
    /// </summary>
    /// <param name="filePath">The path of the MO file.</param>
    public MoLoader(string filePath)
        : this(filePath, new DefaultPluralRuleGenerator())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoLoader"/> class which will try to load a MO file
    /// from the specified stream.
    /// </summary>
    /// <param name="moStream">The stream that contains the MO file data.</param>
    /// <param name="pluralRuleGenerator">The generator that creates the plural rule for a catalog without a valid Plural-Forms header.</param>
    public MoLoader(Stream moStream, IPluralRuleGenerator pluralRuleGenerator)
    {
        this.moStream = moStream ?? throw new ArgumentNullException(nameof(moStream));
        this.PluralRuleGenerator = pluralRuleGenerator ?? throw new ArgumentNullException(nameof(pluralRuleGenerator));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoLoader"/> class which will try to load a MO file
    /// from the specified stream.
    /// </summary>
    /// <param name="moStream">The stream that contains the MO file data.</param>
    public MoLoader(Stream moStream)
        : this(moStream, new DefaultPluralRuleGenerator())
    {
    }

    /// <summary>
    /// Loads translations to the specified catalog using catalog's culture info.
    /// </summary>
    /// <param name="catalog">A catalog instance to load translations to.</param>
    public void Load(Catalog catalog)
    {
        if (this.moStream != null)
        {
            this.Load(this.moStream, catalog);
        }
        else if (this.filePath != null)
        {
            this.Load(this.filePath, catalog);
        }
        else
        {
            this.Load(this.domain!, this.localeDir, catalog);
        }
    }

    /// <summary>
    /// Loads translations to the specified catalog using catalog's culture info from specified locale directory and specified domain.
    /// </summary>
    /// <param name="domain">The catalog domain name, which is the MO file name without its extension.</param>
    /// <param name="localeDir">The locale directory that contains a folder per locale with the MO files.</param>
    /// <param name="catalog">The catalog to load the translations into.</param>
    protected virtual void Load(string domain, string? localeDir, Catalog catalog)
    {
        if (catalog == null)
        {
            throw new ArgumentNullException(nameof(catalog));
        }

        string? path = this.FindTranslationFile(catalog.CultureInfo, domain, localeDir);
        if (path == null)
        {
#if DEBUG
            // Suppress FileNotFound exceptions
            Trace.WriteLine($"Translation file loading fail. Can not find MO file name in locale directory \"{localeDir ?? "\\."}\".", "GetText");
#endif
        }
        else
        {
            this.Load(path, catalog);
        }
    }

    /// <summary>
    /// Loads translations to the specified catalog from specified MO file path.
    /// </summary>
    /// <param name="filePath">The path of the MO file.</param>
    /// <param name="catalog">The catalog to load the translations into.</param>
    protected virtual void Load(string filePath, Catalog catalog)
    {
#if DEBUG
        Trace.WriteLine($"Loading translations from file \"{filePath}\"...", "GetText");
#endif

        using (FileStream stream = File.OpenRead(filePath))
        {
            this.Load(stream, catalog);
        }
    }

    /// <summary>
    /// Loads translations to the specified catalog from specified MO file stream.
    /// </summary>
    /// <param name="moStream">The stream that contains the MO file data.</param>
    /// <param name="catalog">The catalog to load the translations into.</param>
    protected virtual void Load(Stream moStream, Catalog catalog)
    {
        if (catalog == null)
        {
            throw new ArgumentNullException(nameof(catalog));
        }

        CatalogFiller.Fill(catalog, MoFileParser.Parse(moStream), this.PluralRuleGenerator);
    }

    /// <summary>
    /// Finds corresponding translation file using specified culture info, domain and a locale directory.
    /// </summary>
    /// <param name="cultureInfo">The culture to find the translation file for.</param>
    /// <param name="domain">The catalog domain name, which is the MO file name without its extension.</param>
    /// <param name="localeDir">The locale directory that contains a folder per locale with the MO files.</param>
    /// <returns>The path of the first translation file that exists, or <see langword="null"/> if none exists.</returns>
    protected virtual string? FindTranslationFile(CultureInfo cultureInfo, string domain, string? localeDir)
    {
        if (cultureInfo == null)
        {
            throw new ArgumentNullException(nameof(cultureInfo));
        }

        string[] possibleFiles = new[]
        {
            this.GetFileName(localeDir, domain, cultureInfo.Name.Replace('-', '_')),
            this.GetFileName(localeDir, domain, cultureInfo.Name),
            this.GetFileName(localeDir, domain, cultureInfo.TwoLetterISOLanguageName),
        };

        foreach (string possibleFilePath in possibleFiles)
        {
            if (File.Exists(possibleFilePath))
            {
                return possibleFilePath;
            }
        }

        return null;
    }

    /// <summary>
    /// Constructs a standard path to the MO translation file using specified path to the locale directory,
    /// domain and locale's TwoLetterISOLanguageName string.
    /// </summary>
    /// <param name="localeDir">The locale directory that contains a folder per locale with the MO files, or <see langword="null"/> or empty for the application folder, <see cref="AppContext.BaseDirectory"/>.</param>
    /// <param name="domain">The catalog domain name, which is the MO file name without its extension.</param>
    /// <param name="locale">The locale name, which is the name of the folder that contains the MO file.</param>
    /// <returns>The path of the MO file.</returns>
    protected virtual string GetFileName(string? localeDir, string domain, string locale)
    {
        return Path.Combine(string.IsNullOrEmpty(localeDir) ? AppContext.BaseDirectory : localeDir, locale, domain + MoFileExtension);
    }
}