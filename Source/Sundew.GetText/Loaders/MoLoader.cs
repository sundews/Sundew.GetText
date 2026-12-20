// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MoLoader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Loaders;

using System;
using System.Collections.Generic;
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
    /// A catalog's Plural-Forms header decides its plural rule. Only a generator that reads the header itself (<see cref="IPluralRuleTextParser"/>,
    /// such as <see cref="AstPluralRuleGenerator"/>) is given the header and creates the rule of every catalog.
    /// </remarks>
    public IPluralRuleGenerator PluralRuleGenerator { get; private set; }

    /// <summary>
    /// Gets a MO file format parser instance.
    /// </summary>
    public MoFileParser Parser { get; private set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoLoader"/> class which will try to load a MO file
    /// that will be located in the localeDir using the domain name and catalog's culture info.
    /// </summary>
    /// <param name="domain">The catalog domain name, which is the MO file name without its extension.</param>
    /// <param name="localeDir">The locale directory that contains a folder per locale with the MO files.</param>
    /// <param name="pluralRuleGenerator">The generator that creates the plural rule for the catalog.</param>
    /// <param name="parser">The parser that parses the MO file.</param>
    public MoLoader(string domain, string localeDir, IPluralRuleGenerator pluralRuleGenerator, MoFileParser parser)
    {
        this.domain = domain ?? throw new ArgumentNullException(nameof(domain));
        this.localeDir = localeDir ?? throw new ArgumentNullException(nameof(localeDir));
        this.PluralRuleGenerator = pluralRuleGenerator ?? throw new ArgumentNullException(nameof(pluralRuleGenerator));
        this.Parser = parser ?? throw new ArgumentNullException(nameof(parser));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoLoader"/> class which will try to load a MO file
    /// from the specified path.
    /// </summary>
    /// <param name="filePath">The path of the MO file.</param>
    /// <param name="pluralRuleGenerator">The generator that creates the plural rule for the catalog.</param>
    /// <param name="parser">The parser that parses the MO file.</param>
    public MoLoader(string filePath, IPluralRuleGenerator pluralRuleGenerator, MoFileParser parser)
    {
        this.filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
        this.PluralRuleGenerator = pluralRuleGenerator ?? throw new ArgumentNullException(nameof(pluralRuleGenerator));
        this.Parser = parser ?? throw new ArgumentNullException(nameof(parser));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoLoader"/> class which will try to load a MO file
    /// from the specified stream.
    /// </summary>
    /// <param name="moStream">The stream that contains the MO file data.</param>
    /// <param name="pluralRuleGenerator">The generator that creates the plural rule for the catalog.</param>
    /// <param name="parser">The parser that parses the MO file.</param>
    public MoLoader(Stream moStream, IPluralRuleGenerator pluralRuleGenerator, MoFileParser parser)
    {
        this.moStream = moStream ?? throw new ArgumentNullException(nameof(moStream));
        this.PluralRuleGenerator = pluralRuleGenerator ?? throw new ArgumentNullException(nameof(pluralRuleGenerator));
        this.Parser = parser ?? throw new ArgumentNullException(nameof(parser));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoLoader"/> class which will try to load a MO file
    /// that will be located in the localeDir using the domain name and catalog's culture info.
    /// </summary>
    /// <param name="domain">The catalog domain name, which is the MO file name without its extension.</param>
    /// <param name="localeDir">The locale directory that contains a folder per locale with the MO files.</param>
    /// <param name="pluralRuleGenerator">The generator that creates the plural rule for the catalog.</param>
    public MoLoader(string domain, string localeDir, IPluralRuleGenerator pluralRuleGenerator)
        : this(domain, localeDir, pluralRuleGenerator, new MoFileParser())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoLoader"/> class which will try to load a MO file
    /// that will be located in the localeDir using the domain name and catalog's culture info.
    /// </summary>
    /// <param name="domain">The catalog domain name, which is the MO file name without its extension.</param>
    /// <param name="localeDir">The locale directory that contains a folder per locale with the MO files.</param>
    /// <param name="parser">The parser that parses the MO file.</param>
    public MoLoader(string domain, string localeDir, MoFileParser parser)
        : this(domain, localeDir, new DefaultPluralRuleGenerator(), parser)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoLoader"/> class which will try to load a MO file
    /// that will be located in the localeDir using the domain name and catalog's culture info.
    /// </summary>
    /// <param name="domain">The catalog domain name, which is the MO file name without its extension.</param>
    /// <param name="localeDir">The locale directory that contains a folder per locale with the MO files.</param>
    public MoLoader(string domain, string localeDir)
        : this(domain, localeDir, new DefaultPluralRuleGenerator(), new MoFileParser())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoLoader"/> class which will try to load a MO file
    /// from the specified path.
    /// </summary>
    /// <param name="filePath">The path of the MO file.</param>
    /// <param name="pluralRuleGenerator">The generator that creates the plural rule for the catalog.</param>
    public MoLoader(string filePath, IPluralRuleGenerator pluralRuleGenerator)
        : this(filePath, pluralRuleGenerator, new MoFileParser())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoLoader"/> class which will try to load a MO file
    /// from the specified path.
    /// </summary>
    /// <param name="filePath">The path of the MO file.</param>
    /// <param name="parser">The parser that parses the MO file.</param>
    public MoLoader(string filePath, MoFileParser parser)
        : this(filePath, new DefaultPluralRuleGenerator(), parser)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoLoader"/> class which will try to load a MO file
    /// from the specified path.
    /// </summary>
    /// <param name="filePath">The path of the MO file.</param>
    public MoLoader(string filePath)
        : this(filePath, new DefaultPluralRuleGenerator(), new MoFileParser())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoLoader"/> class which will try to load a MO file
    /// from the specified stream.
    /// </summary>
    /// <param name="moStream">The stream that contains the MO file data.</param>
    /// <param name="pluralRuleGenerator">The generator that creates the plural rule for the catalog.</param>
    public MoLoader(Stream moStream, IPluralRuleGenerator pluralRuleGenerator)
        : this(moStream, pluralRuleGenerator, new MoFileParser())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoLoader"/> class which will try to load a MO file
    /// from the specified stream.
    /// </summary>
    /// <param name="moStream">The stream that contains the MO file data.</param>
    /// <param name="parser">The parser that parses the MO file.</param>
    public MoLoader(Stream moStream, MoFileParser parser)
        : this(moStream, new DefaultPluralRuleGenerator(), parser)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoLoader"/> class which will try to load a MO file
    /// from the specified stream.
    /// </summary>
    /// <param name="moStream">The stream that contains the MO file data.</param>
    public MoLoader(Stream moStream)
        : this(moStream, new DefaultPluralRuleGenerator(), new MoFileParser())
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
        MoFile parsedMoFile = this.Parser.Parse(moStream);

        this.Load(parsedMoFile, catalog);
    }

    /// <summary>
    /// Loads translations to the specified catalog using specified MO file parser.
    /// </summary>
    /// <param name="parsedMoFile">The parsed MO file.</param>
    /// <param name="catalog">The catalog to load the translations into.</param>
    protected virtual void Load(MoFile parsedMoFile, Catalog catalog)
    {
        if (parsedMoFile == null)
        {
            throw new ArgumentNullException(nameof(parsedMoFile));
        }

        if (catalog == null)
        {
            throw new ArgumentNullException(nameof(catalog));
        }

        foreach (KeyValuePair<string, string[]> translation in parsedMoFile.Translations)
        {
            if (!catalog.Translations.ContainsKey(translation.Key))
            {
                catalog.Translations.Add(translation.Key, translation.Value);
            }
            else
            {
#if DEBUG
                Trace.WriteLine($"Duplicate Translation Key: \"{translation.Key}\".", "GetText");
#endif
            }
        }

        parsedMoFile.Headers.TryGetValue("Plural-Forms", out string? pluralForms);
        if (pluralForms != null && this.PluralRuleGenerator is IPluralRuleTextParser generator)
        {
            generator.SetPluralRuleText(pluralForms);
        }

        if (parsedMoFile.Headers.TryGetValue("Language", out string? language))
        {
            try
            {
                CultureInfo cultureInfo = new CultureInfo(language);
                if (!cultureInfo.Equals(catalog.CultureInfo))
                {
#if DEBUG
                    Trace.WriteLine($"Updating catalog's CultureInfo from {catalog.CultureInfo.Name} to {language} from file.", "GetText");
#endif
                    catalog.UpdateCultureInfo(cultureInfo);
                }
            }
            catch (CultureNotFoundException)
            {
#if DEBUG
                Trace.WriteLine($"Could not create CultureInfo from language code {language}.", "GetText");
#endif
            }
        }

        catalog.PluralRule = this.CreatePluralRule(pluralForms, catalog.CultureInfo);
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

    /// <summary>
    /// Creates the plural rule of a catalog: the rule of its Plural-Forms header, or the rule <see cref="PluralRuleGenerator"/> creates for the culture
    /// when the catalog has no header, the header is malformed, or <see cref="PluralRuleGenerator"/> reads the header itself (<see cref="IPluralRuleTextParser"/>).
    /// </summary>
    /// <param name="pluralForms">The value of the Plural-Forms header, or <see langword="null"/>.</param>
    /// <param name="cultureInfo">The culture of the catalog.</param>
    /// <returns>The plural rule.</returns>
    private IPluralRule CreatePluralRule(string? pluralForms, CultureInfo cultureInfo)
    {
        // A generator that reads the header itself (the tree interpreter, as MoAstPluralLoader uses) was given the header above.
        if (string.IsNullOrWhiteSpace(pluralForms) || this.PluralRuleGenerator is IPluralRuleTextParser)
        {
            return this.PluralRuleGenerator.CreateRule(cultureInfo);
        }

        // NativeAOT section of the plan: the header is always read, so the plural forms do not depend on culture data.
        if (PluralForms.TryParse(pluralForms, out var parsedPluralForms))
        {
            return parsedPluralForms.CreateRule();
        }

        Trace.TraceWarning("GetText: the Plural-Forms header \"{0}\" is malformed; the plural rule of the culture \"{1}\" is used instead.", pluralForms, cultureInfo.Name);
        return this.PluralRuleGenerator.CreateRule(cultureInfo);
    }
}