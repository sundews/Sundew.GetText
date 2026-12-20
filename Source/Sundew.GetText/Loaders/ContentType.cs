// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ContentType.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Loaders;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

/// <summary>
/// A parsed MIME content type, such as the Content-Type header of a MO file.
/// </summary>
internal partial class ContentType
{
    private const string ContentTypePattern = @"^(?<type>\w+)\/(?<subType>\w+)(?:\s*;\s*(?<paramName>\w+)\s*=\s*(?<paramValue>(?:[0-9\w_-]+)|(?:"".+ "")))*";
#if !NET8_0_OR_GREATER
    private static readonly Regex ContentTypeRegex = new Regex(ContentTypePattern, RegexOptions.IgnoreCase);
#endif
    private readonly IDictionary<string, string> parameters;

    public ContentType(string contentType)
    {
        if (contentType == null)
        {
            throw new ArgumentNullException(nameof(contentType));
        }

        if (string.IsNullOrEmpty(contentType))
        {
            throw new ArgumentException("Parameter cannot be an empty string", nameof(contentType));
        }

        this.Source = contentType;
        this.parameters = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        this.ParseValue();
    }

    public string Source { get; private set; }

    public string Type { get; private set; }

    public string SubType { get; private set; }

    public string MediaType => this.Type + "/" + this.SubType;

    public string? CharSet => this.GetParameter("charset");

    public string? GetParameter(string name)
    {
        this.parameters.TryGetValue(name, out string? value);
        return value;
    }

#if NET8_0_OR_GREATER
    [GeneratedRegex(ContentTypePattern, RegexOptions.IgnoreCase)]
    private static partial Regex GetContentTypeRegex();
#else
    private static Regex GetContentTypeRegex() => ContentTypeRegex;
#endif

    [MemberNotNull(nameof(Type))]
    [MemberNotNull(nameof(SubType))]
    private void ParseValue()
    {
        Match match = GetContentTypeRegex().Match(this.Source);
        if (!match.Success)
        {
            throw new FormatException("Failed to parse content type: invalid format");
        }

        this.Type = match.Groups["type"].Value;
        this.SubType = match.Groups["subType"].Value;

        CaptureCollection paramNames = match.Groups["paramName"].Captures;
        CaptureCollection paramValues = match.Groups["paramValue"].Captures;

        for (int i = 0; i < paramNames.Count; i++)
        {
            Capture paramName = paramNames[i];
            Capture paramValue = paramValues[i];

            string name = paramName.Value;
            string value = paramValue.Value;

            this.parameters[name] = value;
        }
    }
}
