// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DiagnosticInfo.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Model;

using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

/// <summary>
/// A diagnostic found while building a pipeline model, kept as equatable data: a <see cref="Location"/> or a symbol in a model would make its step never cache.
/// </summary>
/// <param name="Id">The descriptor id, such as SGT1101.</param>
/// <param name="FilePath">The file path, or <see langword="null"/> for no location.</param>
/// <param name="Span">The span in the file.</param>
/// <param name="LineSpan">The line span in the file.</param>
/// <param name="Arguments">The message arguments.</param>
internal sealed record DiagnosticInfo(string Id, string? FilePath, TextSpan Span, LinePositionSpan LineSpan, EquatableArray<string> Arguments)
{
    /// <summary>
    /// Creates a diagnostic info from a location.
    /// </summary>
    /// <param name="descriptor">The descriptor.</param>
    /// <param name="location">The location, or <see langword="null"/>.</param>
    /// <param name="arguments">The message arguments.</param>
    /// <returns>The diagnostic info.</returns>
    public static DiagnosticInfo Create(DiagnosticDescriptor descriptor, Location? location, params string[] arguments)
    {
        var argumentArray = new EquatableArray<string>(arguments.ToImmutableArray());
        if (location is null || location.Kind == LocationKind.None)
        {
            return new DiagnosticInfo(descriptor.Id, null, default, default, argumentArray);
        }

        var lineSpan = location.GetLineSpan();
        return new DiagnosticInfo(descriptor.Id, lineSpan.Path ?? string.Empty, location.SourceSpan, lineSpan.Span, argumentArray);
    }

    /// <summary>
    /// Creates a diagnostic info for a span of a file that is not a syntax tree, such as an additional file.
    /// </summary>
    /// <param name="descriptor">The descriptor.</param>
    /// <param name="filePath">The file path.</param>
    /// <param name="span">The span.</param>
    /// <param name="lineSpan">The line span.</param>
    /// <param name="arguments">The message arguments.</param>
    /// <returns>The diagnostic info.</returns>
    public static DiagnosticInfo Create(DiagnosticDescriptor descriptor, string filePath, TextSpan span, LinePositionSpan lineSpan, params string[] arguments)
    {
        return new DiagnosticInfo(descriptor.Id, filePath, span, lineSpan, new EquatableArray<string>(arguments.ToImmutableArray()));
    }

    /// <summary>
    /// Creates the diagnostic.
    /// </summary>
    /// <returns>The diagnostic.</returns>
    public Diagnostic ToDiagnostic()
    {
        var location = this.FilePath is null ? Location.None : Location.Create(this.FilePath, this.Span, this.LineSpan);
        return Diagnostic.Create(Diagnostics.Get(this.Id), location, this.Arguments.Cast<object>().ToArray());
    }
}
