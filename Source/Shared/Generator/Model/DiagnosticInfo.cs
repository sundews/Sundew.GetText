// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DiagnosticInfo.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

// Linked into the WinUI generator too, where it lands in that generator's namespace and reads that generator's descriptor table.
#if SUNDEW_GETTEXT_WINUI_GENERATOR
namespace Sundew.GetText.WinUI.Generator.Model;
#else
namespace Sundew.GetText.Xaml.Generator.Model;
#endif

using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using Sundew.GetText.Generator.Model;

/// <summary>
/// A diagnostic found while building a pipeline model, kept as equatable data: a <see cref="Location"/> or a symbol in a model would make its step never cache.
/// </summary>
/// <param name="Id">The descriptor id, such as SGT3002.</param>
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
    /// Creates a diagnostic info at a 1-based line and column of a XAML file.
    /// </summary>
    /// <param name="descriptor">The descriptor.</param>
    /// <param name="filePath">The file path.</param>
    /// <param name="line">The 1-based line.</param>
    /// <param name="column">The 1-based column.</param>
    /// <param name="arguments">The message arguments.</param>
    /// <returns>The diagnostic info.</returns>
    public static DiagnosticInfo At(DiagnosticDescriptor descriptor, string filePath, int line, int column, params string[] arguments)
    {
        var position = new LinePosition(line > 0 ? line - 1 : 0, column > 0 ? column - 1 : 0);
        return Create(descriptor, filePath, default, new LinePositionSpan(position, position), arguments);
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
