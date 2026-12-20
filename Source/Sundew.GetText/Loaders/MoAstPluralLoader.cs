// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MoAstPluralLoader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Loaders;

using System.IO;

using Sundew.GetText.Plural;

/// <summary>
/// A catalog loader that loads data from files in the GNU/Gettext MO file format and generates
/// a plural form rule using <see cref="AstPluralRuleGenerator"/>.
/// </summary>
public class MoAstPluralLoader : MoLoader
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MoAstPluralLoader"/> class which will try to load a MO file
    /// that will be located in the localeDir using the domain name and catalog's culture info.
    /// <see cref="AstPluralRuleGenerator"/> will be used to generate a plural form rule.
    /// </summary>
    /// <param name="domain">The catalog domain name, which is the MO file name without its extension.</param>
    /// <param name="localeDir">The locale directory that contains a folder per locale with the MO files.</param>
    /// <param name="parser">The parser that parses the MO file.</param>
    public MoAstPluralLoader(string domain, string localeDir, MoFileParser parser)
        : base(domain, localeDir, new AstPluralRuleGenerator(), parser)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoAstPluralLoader"/> class which will try to load a MO file
    /// from the specified path.
    /// <see cref="AstPluralRuleGenerator"/> will be used to generate a plural form rule.
    /// </summary>
    /// <param name="filePath">The path of the MO file.</param>
    /// <param name="parser">The parser that parses the MO file.</param>
    public MoAstPluralLoader(string filePath, MoFileParser parser)
        : base(filePath, new AstPluralRuleGenerator(), parser)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoAstPluralLoader"/> class which will try to load a MO file
    /// from the specified stream.
    /// <see cref="AstPluralRuleGenerator"/> will be used to generate a plural form rule.
    /// </summary>
    /// <param name="moStream">The stream that contains the MO file data.</param>
    /// <param name="parser">The parser that parses the MO file.</param>
    public MoAstPluralLoader(Stream moStream, MoFileParser parser)
        : base(moStream, new AstPluralRuleGenerator(), parser)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoAstPluralLoader"/> class which will try to load a MO file
    /// that will be located in the localeDir using the domain name and catalog's culture info.
    /// <see cref="AstPluralRuleGenerator"/> will be used to generate a plural form rule.
    /// </summary>
    /// <param name="domain">The catalog domain name, which is the MO file name without its extension.</param>
    /// <param name="localeDir">The locale directory that contains a folder per locale with the MO files.</param>
    public MoAstPluralLoader(string domain, string localeDir)
        : base(domain, localeDir, new AstPluralRuleGenerator())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoAstPluralLoader"/> class which will try to load a MO file
    /// from the specified path.
    /// <see cref="AstPluralRuleGenerator"/> will be used to generate a plural form rule.
    /// </summary>
    /// <param name="filePath">The path of the MO file.</param>
    public MoAstPluralLoader(string filePath)
        : base(filePath, new AstPluralRuleGenerator())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MoAstPluralLoader"/> class which will try to load a MO file
    /// from the specified stream.
    /// <see cref="AstPluralRuleGenerator"/> will be used to generate a plural form rule.
    /// </summary>
    /// <param name="moStream">The stream that contains the MO file data.</param>
    public MoAstPluralLoader(Stream moStream)
        : base(moStream, new AstPluralRuleGenerator())
    {
    }
}