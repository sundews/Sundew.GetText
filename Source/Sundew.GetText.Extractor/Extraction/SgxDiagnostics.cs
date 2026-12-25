// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SgxDiagnostics.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction;

using System.Collections.Generic;

/// <summary>
/// The diagnostics of <c>sgx extract</c> and their levels.
/// </summary>
internal static class SgxDiagnostics
{
    /// <summary>A text or context is not a constant.</summary>
    public const string NotConstant = "SGX0001";

    /// <summary>An interpolated string is formatted before the call.</summary>
    public const string FormattedBeforeCall = "SGX0002";

    /// <summary>A domain or the catalog or manager form could not be resolved; what sgx assumed.</summary>
    public const string Assumed = "SGX0003";

    /// <summary>An interpolated string whose holes may all be constants, which the run time may see as a constant string.</summary>
    public const string ConstantHoles = "SGX0004";

    /// <summary>One key with two different msgid_plural values.</summary>
    public const string PluralConflict = "SGX0005";

    /// <summary>One key formatted at one call site and not at another.</summary>
    public const string FormattedMismatch = "SGX0006";

    /// <summary>A XAML file does not parse.</summary>
    public const string InvalidXaml = "SGX0007";

    /// <summary>A XAML usage the scanner rejects, or one without text or value; an alias call that cannot say what it looks up.</summary>
    public const string InvalidUsage = "SGX0008";

    /// <summary>An enum looked up under another context.</summary>
    public const string EnumContext = "SGX0009";

    /// <summary>A domain no input project owns.</summary>
    public const string ForeignDomain = "SGX0010";

    /// <summary>An empty msgid.</summary>
    public const string EmptyMsgId = "SGX0011";

    /// <summary>A C# file with syntax errors.</summary>
    public const string SyntaxErrors = "SGX0012";

    /// <summary>A text given by a name that is no constant of the project, such as a <c>LocalizableText</c>; nothing extracted.</summary>
    public const string NotExtracted = "SGX0013";

    /// <summary>Two projects with one domain.</summary>
    public const string SharedDomain = "SGX0014";

    /// <summary>Malformed braces in a formatted text.</summary>
    public const string MalformedBraces = "SGX0015";

    /// <summary>An enum the generator skips.</summary>
    public const string EnumSkipped = "SGX0016";

    /// <summary>A hole whose alignment is a named constant.</summary>
    public const string ConstantAlignment = "SGX0017";

    /// <summary>A XAML text with holes and nothing to fill them: the run time formats it anyway.</summary>
    public const string HolesWithoutArguments = "SGX0018";

    /// <summary>A library's markup extension whose library is not an input project, so its domain is not known.</summary>
    public const string UnknownLibrary = "SGX0019";

    /// <summary>A XAML NullText with braces, which it shows as written: a NullText is never formatted.</summary>
    public const string NullTextBraces = "SGX0020";

    /// <summary>A <c>SundewGetTextAlias</c> that cannot be used: no <c>As</c>, not one built-in shape and one method name, or a method name sgx already extracts; or whose <c>Generate</c> is neither <c>true</c> nor <c>false</c>.</summary>
    public const string InvalidAlias = "SGX0021";

    /// <summary>An alias call read by name alone: the alias has no declaration in the project, the call fits none, or its receiver is not the declaring type.</summary>
    public const string AliasByName = "SGX0022";

    /// <summary>A project MSBuild could not evaluate, so its .csproj is read alone.</summary>
    public const string NotEvaluated = "SGX0023";

    /// <summary>A library's markup extension whose XML namespace maps the extensions of several input projects.</summary>
    public const string AmbiguousLibrary = "SGX0024";

    private static readonly Dictionary<string, SgxDiagnosticLevel> Levels = new Dictionary<string, SgxDiagnosticLevel>
    {
        [NotConstant] = SgxDiagnosticLevel.Warning,
        [FormattedBeforeCall] = SgxDiagnosticLevel.Warning,
        [Assumed] = SgxDiagnosticLevel.Info,
        [ConstantHoles] = SgxDiagnosticLevel.Warning,
        [PluralConflict] = SgxDiagnosticLevel.Warning,
        [FormattedMismatch] = SgxDiagnosticLevel.Info,
        [InvalidXaml] = SgxDiagnosticLevel.Warning,
        [InvalidUsage] = SgxDiagnosticLevel.Warning,
        [EnumContext] = SgxDiagnosticLevel.Info,
        [ForeignDomain] = SgxDiagnosticLevel.Warning,
        [EmptyMsgId] = SgxDiagnosticLevel.Error,
        [SyntaxErrors] = SgxDiagnosticLevel.Info,
        [NotExtracted] = SgxDiagnosticLevel.Info,
        [SharedDomain] = SgxDiagnosticLevel.Warning,
        [MalformedBraces] = SgxDiagnosticLevel.Warning,
        [EnumSkipped] = SgxDiagnosticLevel.Info,
        [ConstantAlignment] = SgxDiagnosticLevel.Info,
        [HolesWithoutArguments] = SgxDiagnosticLevel.Warning,
        [UnknownLibrary] = SgxDiagnosticLevel.Warning,
        [NullTextBraces] = SgxDiagnosticLevel.Warning,
        [InvalidAlias] = SgxDiagnosticLevel.Warning,
        [AliasByName] = SgxDiagnosticLevel.Info,
        [NotEvaluated] = SgxDiagnosticLevel.Warning,
        [AmbiguousLibrary] = SgxDiagnosticLevel.Warning,
    };

    /// <summary>
    /// Creates a diagnostic.
    /// </summary>
    /// <param name="id">The id.</param>
    /// <param name="path">The file.</param>
    /// <param name="line">The 1-based line.</param>
    /// <param name="column">The 1-based column.</param>
    /// <param name="message">The message.</param>
    /// <returns>The diagnostic.</returns>
    public static SgxDiagnostic Create(string id, string path, int line, int column, string message)
    {
        return new SgxDiagnostic(id, Levels[id], path, line, column, message);
    }
}
