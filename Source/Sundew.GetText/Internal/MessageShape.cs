// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MessageShape.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.Diagnostics;

/// <summary>
/// Everything about the shape of an interpolated text or plural that does not change from call to call: its <see cref="MsgIdShape"/>, the
/// numbered format of the legacy <see cref="Catalog"/> API and the translations converted to indexed formats. Shared by every call with the
/// same shape through <see cref="MessageShapeCache"/>.
/// </summary>
internal sealed class MessageShape : ICodeFormats
{
    private readonly TranslationConversions conversions = new TranslationConversions();
    private readonly bool valuesAreArguments;

    /// <summary>
    /// Initializes a new instance of the <see cref="MessageShape"/> class.
    /// </summary>
    /// <param name="shape">The msgid shape.</param>
    /// <param name="numberedFormat">The numbered composite format of the text, one placeholder per hole; empty for a plural.</param>
    public MessageShape(MsgIdShape shape, string numberedFormat)
    {
        this.Shape = shape;
        this.NumberedFormat = numberedFormat;
        var valuesAreArguments = true;
        for (var argument = 0; argument < shape.Sources.Length; argument++)
        {
            valuesAreArguments &= shape.Sources[argument] == argument;
        }

        this.valuesAreArguments = valuesAreArguments;
    }

    /// <summary>
    /// Gets the msgid shape.
    /// </summary>
    public MsgIdShape Shape { get; }

    /// <summary>
    /// Gets the numbered composite format of the text, such as <c>{0} of {1:N0} files</c>, which the legacy <see cref="Catalog"/> API
    /// looks up and formats with the values of the holes.
    /// </summary>
    public string NumberedFormat { get; }

    /// <summary>
    /// Gets the number of arguments.
    /// </summary>
    public int ArgumentCount => this.Shape.Names.Length;

    /// <summary>
    /// Gets the arguments of a text from the values of its holes.
    /// </summary>
    /// <param name="values">The values of the holes, from index 0.</param>
    /// <param name="mayShare">Whether the values may be returned themselves when the arguments are the first values, in order.</param>
    /// <returns>The arguments, from index 0; an array that may be longer than <see cref="ArgumentCount"/> when shared.</returns>
    public object?[] GetArguments(object?[] values, bool mayShare)
    {
        if (mayShare && this.valuesAreArguments)
        {
            return values;
        }

        var sources = this.Shape.Sources;
        var arguments = new object?[sources.Length];
        for (var argument = 0; argument < arguments.Length; argument++)
        {
            arguments[argument] = values[sources[argument]];
        }

        return arguments;
    }

    /// <summary>
    /// Gets the arguments of a plural from the values of the holes of its plural text and its singular text.
    /// </summary>
    /// <param name="pluralValues">The values of the plural text's holes.</param>
    /// <param name="singularValues">The values of the singular text's holes, or <see langword="null"/> for a constant singular text.</param>
    /// <returns>The arguments, a new array of <see cref="ArgumentCount"/> elements.</returns>
    public object?[] GetPluralArguments(object?[] pluralValues, object?[]? singularValues)
    {
        var sources = this.Shape.Sources;
        var arguments = new object?[sources.Length];
        for (var argument = 0; argument < arguments.Length; argument++)
        {
            var source = sources[argument];
            arguments[argument] = source >= 0 ? pluralValues[source] : singularValues![~source];
        }

        return arguments;
    }

    /// <summary>
    /// Finds the arguments written like the count of a plural, by <see cref="MsgIdShape.FindCountArguments(string?)"/>.
    /// </summary>
    /// <param name="countExpression">The source text of the count, or <see langword="null"/>.</param>
    /// <returns>The mask of the count's arguments; 0 when <paramref name="countExpression"/> is <see langword="null"/>.</returns>
    public ulong FindCountArguments(string? countExpression)
    {
        return this.Shape.FindCountArguments(countExpression);
    }

    /// <summary>
    /// Converts a translation (one msgstr, or one plural form of it) to an indexed composite format by <see cref="NamedHoles.TryConvert"/>,
    /// once per translation: the result is kept with this shape, keyed by the translation's reference, which is the catalog entry's.
    /// </summary>
    /// <param name="translation">The translation.</param>
    /// <returns>The indexed format, or <see langword="null"/> when the translation is rejected (traced once), so the msgid is shown.</returns>
    public string? ConvertTranslation(string translation)
    {
        return this.conversions.GetOrConvert(translation, static (x, shape) => shape.Convert(x), this);
    }

    /// <inheritdoc/>
    public string? GetCodeFormat(string translation)
    {
        return NamedHoles.TryConvertWithCodeFormats(translation, this.Shape.Names, this.Shape.Suffixes, this.Shape.IsNumbered);
    }

    private string? Convert(string translation)
    {
        var shape = this.Shape;
        var format = NamedHoles.TryConvert(translation, shape.Names, shape.Suffixes, shape.IsNumbered);
        if (format is null && SafeFormat.IsFirstFailure(translation))
        {
            Trace.TraceWarning($"Sundew.GetText: the translation \"{translation}\" of \"{shape.PluralMsgId ?? shape.MsgId}\" has malformed braces or a hole that is not one of its arguments ({string.Join(", ", shape.Names)}), so the msgid is shown instead.");
        }

        return format;
    }
}
