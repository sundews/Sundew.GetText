// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizeFormat.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using Sundew.GetText.Internal;

/// <summary>
/// The interpolated string handler of the localization API: <c>$"{done} of {total} files"</c> has the named msgid
/// <c>{done} of {total} files</c> and the arguments <c>[done, total]</c>. Where GetText.NET took a <see cref="System.FormattableString"/>,
/// Sundew.GetText takes a <see cref="LocalizeFormat"/>.
/// </summary>
/// <remarks>
/// <para>
/// The handler builds no string: it keeps the values of the holes and the texts the compiler passes (the literals, the source text of each
/// hole's expression, the alignments and the formats). The msgid is built once per shape of the call and cached, by the rule of
/// <see cref="Id"/>.
/// </para>
/// <para>
/// A string converts to a <see cref="LocalizeFormat"/> with that string as the msgid and no arguments. <c>default(LocalizeFormat)</c> has
/// an empty msgid.
/// </para>
/// </remarks>
[InterpolatedStringHandler]
public struct LocalizeFormat
{
    private static readonly object?[] NoArguments = Array.Empty<object?>();
    private readonly string? text;

    // The values of the holes in [0, capacity), the source texts of their expressions in [capacity, 2 * capacity), their formats in
    // [2 * capacity, 3 * capacity) and the literal before hole i at 3 * capacity + i; the literal after the last hole follows it.
    private object?[]? slots;
    private int[]? alignments;
    private int capacity;
    private int holeCount;
    private bool isJoined;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizeFormat"/> struct for an interpolated string.
    /// </summary>
    /// <param name="literalLength">The number of literal characters.</param>
    /// <param name="formattedCount">The number of holes.</param>
    public LocalizeFormat(int literalLength, int formattedCount)
    {
        var capacity = Math.Max(formattedCount, 0);
        this.text = null;
        this.slots = new object?[(4 * capacity) + 1];
        this.alignments = null;
        this.capacity = capacity;
        this.holeCount = 0;
        this.isJoined = false;
    }

    private LocalizeFormat(string text)
    {
        this.text = text;
        this.slots = null;
        this.alignments = null;
        this.capacity = 0;
        this.holeCount = 0;
        this.isJoined = false;
    }

    /// <summary>
    /// Gets the msgid: the literals with their braces doubled and each hole as <c>{name}</c>, without alignment and format.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A hole's name is the name path of its expression: identifiers joined by <c>.</c> or <c>?.</c>, with whitespace, <c>@</c>,
    /// <c>!</c>, outer parentheses, a cast to an integral type and a leading <c>this.</c> or <c>base.</c> removed: <c>done</c>,
    /// <c>files.Count</c>, <c>this.total</c> (total), <c>maybe?.Count</c> (maybe.Count), <c>@event</c> (event), <c>(int)count</c> (count).
    /// Any other expression, such as <c>GetCount()</c>, <c>a + b</c>, <c>items[0]</c> or a literal, is named by its argument index, such as
    /// <c>{0}</c>.
    /// </para>
    /// <para>
    /// The arguments are the distinct holes in order of first appearance. Name paths with the same name, the same cast to an integral type
    /// (or none), the same alignment and the same format are one argument, which shows the first hole's value: <c>$"{this.total} of {total}"</c>
    /// has the msgid <c>{total} of {total}</c> and one argument, as have <c>{total!}</c> and <c>{total}</c>, or <c>{a?.B}</c> and
    /// <c>{a.B}</c>. A cast counts, since it may give another value: in <c>$"{ratio} vs {(int)ratio}"</c> the later hole is named by its
    /// argument index, <c>{ratio} vs {1}</c>, and so is a hole whose name an earlier hole has with another alignment or format. The texts
    /// cannot show that <c>this.n</c> and a local <c>n</c> are different values, or that <c>base.Name</c> calls another member than
    /// <c>Name</c>; the analyzer reports such holes (SGT0009). Any other expression is evaluated for each hole, so each of its holes is an
    /// argument of its own: <c>$"{Next()} and {Next()}"</c> has the msgid <c>{0} and {1}</c>.
    /// </para>
    /// </remarks>
    public readonly string Id => this.text ?? (this.slots is null ? string.Empty : this.GetShape()!.Shape.MsgId);

    /// <summary>
    /// Gets the numbered composite format with one placeholder per hole, such as <c>{0} of {1:N0} files</c>: the msgid the
    /// <see cref="Catalog"/> API looks up, which it formats with <see cref="Arguments"/>. The localization manager and the
    /// <c>L</c>-family shorthand use <see cref="Id"/> instead.
    /// </summary>
    public readonly string Format => this.text ?? (this.slots is null ? string.Empty : this.GetShape()!.NumberedFormat);

    /// <summary>
    /// Gets the values of the holes, in order, one per hole.
    /// </summary>
    public readonly IReadOnlyList<object?> Arguments => this.holeCount == 0 ? NoArguments : new ArraySegment<object?>(this.slots!, 0, this.holeCount);

    /// <summary>
    /// Gets the values of the holes from index 0, in an array that may be longer than the number of holes.
    /// </summary>
    internal readonly object?[] Values => this.slots ?? NoArguments;

    /// <summary>
    /// Gets the number of holes.
    /// </summary>
    internal readonly int HoleCount => this.holeCount;

    /// <summary>
    /// Gets the text of a <see cref="LocalizeFormat"/> converted from a string (an empty string for <c>default</c>), or
    /// <see langword="null"/> for an interpolated string.
    /// </summary>
    internal readonly string? PlainText => this.text ?? (this.slots is null ? string.Empty : null);

    /// <summary>
    /// Gets a value indicating whether two literals were appended in a row, which the compiler does only for <c>$"a" + $"b"</c>: the joined
    /// literal is a new string on every call, so the shape is not cached.
    /// </summary>
    internal readonly bool IsJoined => this.isJoined;

    /// <summary>
    /// Gets the slots of the handler, for <see cref="MessageShapeCache"/>.
    /// </summary>
    internal readonly object?[]? Slots => this.slots;

    /// <summary>
    /// Gets the capacity of the slots, for <see cref="MessageShapeCache"/>.
    /// </summary>
    internal readonly int Capacity => this.capacity;

    /// <summary>
    /// Converts a string to a <see cref="LocalizeFormat"/> with that string as the msgid and no arguments.
    /// </summary>
    /// <param name="text">The text.</param>
    public static implicit operator LocalizeFormat(string text)
    {
        return FromString(text);
    }

    /// <summary>
    /// Creates a <see cref="LocalizeFormat"/> with the specified string as the msgid and no arguments.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The format.</returns>
    public static LocalizeFormat FromString(string text)
    {
        return new LocalizeFormat(text ?? throw new ArgumentNullException(nameof(text)));
    }

    /// <summary>
    /// Appends a literal part of the interpolated string.
    /// </summary>
    /// <param name="value">The literal.</param>
    public void AppendLiteral(string value)
    {
        var slots = this.GetSlots();
        ref var gap = ref slots[(3 * this.capacity) + this.holeCount];
        if (gap is null)
        {
            gap = value;
            return;
        }

        gap = string.Concat((string)gap, value);
        this.isJoined = true;
    }

    /// <summary>
    /// Appends a hole.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="expression">The source text of the hole's expression, filled in by the compiler; it names the hole. Do not pass it.</param>
    public void AppendFormatted<T>(T value, [CallerArgumentExpression("value")] string? expression = null)
    {
        this.AppendHole(value, 0, null, expression);
    }

    /// <summary>
    /// Appends a hole with a format.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="format">The format string.</param>
    /// <param name="expression">The source text of the hole's expression, filled in by the compiler; it names the hole. Do not pass it.</param>
    public void AppendFormatted<T>(T value, string? format, [CallerArgumentExpression("value")] string? expression = null)
    {
        this.AppendHole(value, 0, format, expression);
    }

    /// <summary>
    /// Appends a hole with an alignment.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="alignment">The alignment.</param>
    /// <param name="expression">The source text of the hole's expression, filled in by the compiler; it names the hole. Do not pass it.</param>
    public void AppendFormatted<T>(T value, int alignment, [CallerArgumentExpression("value")] string? expression = null)
    {
        this.AppendHole(value, alignment, null, expression);
    }

    /// <summary>
    /// Appends a hole with an alignment and a format.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="alignment">The alignment.</param>
    /// <param name="format">The format string.</param>
    /// <param name="expression">The source text of the hole's expression, filled in by the compiler; it names the hole. Do not pass it.</param>
    public void AppendFormatted<T>(T value, int alignment, string? format, [CallerArgumentExpression("value")] string? expression = null)
    {
        this.AppendHole(value, alignment, format, expression);
    }

    /// <summary>
    /// Appends a hole whose value is a span of characters, stored as a string.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="expression">The source text of the hole's expression, filled in by the compiler; it names the hole. Do not pass it.</param>
    public void AppendFormatted(ReadOnlySpan<char> value, [CallerArgumentExpression("value")] string? expression = null)
    {
        this.AppendHole(value.ToString(), 0, null, expression);
    }

    /// <summary>
    /// Appends a hole whose value is a string.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="expression">The source text of the hole's expression, filled in by the compiler; it names the hole. Do not pass it.</param>
    public void AppendFormatted(string? value, [CallerArgumentExpression("value")] string? expression = null)
    {
        this.AppendHole(value, 0, null, expression);
    }

    /// <summary>
    /// Returns the numbered composite format.
    /// </summary>
    /// <returns>The <see cref="Format"/>.</returns>
    public override readonly string ToString()
    {
        return this.Format;
    }

    /// <summary>
    /// Gets the shape of this interpolated string from <see cref="MessageShapeCache"/>.
    /// </summary>
    /// <returns>The shape, or <see langword="null"/> for a <see cref="LocalizeFormat"/> converted from a string or <c>default</c>.</returns>
    internal readonly MessageShape? GetShape()
    {
        return this.slots is null ? null : MessageShapeCache.GetText(in this);
    }

    /// <summary>
    /// Gets the values of the holes as an array that the caller may keep, one per hole.
    /// </summary>
    /// <returns>A copy of the values.</returns>
    internal readonly object?[] CopyArguments()
    {
        if (this.holeCount == 0)
        {
            return NoArguments;
        }

        var copy = new object?[this.holeCount];
        Array.Copy(this.slots!, copy, this.holeCount);
        return copy;
    }

    /// <summary>
    /// Gets the source text of a hole's expression, as the compiler passed it.
    /// </summary>
    /// <param name="index">The index of the hole.</param>
    /// <returns>The text, or <see langword="null"/> when there is no such hole or the text was not passed.</returns>
    internal readonly string? GetExpression(int index)
    {
        return index < 0 || index >= this.holeCount ? null : (string?)this.slots![this.capacity + index];
    }

    /// <summary>
    /// Gets the alignment of a hole.
    /// </summary>
    /// <param name="index">The index of the hole.</param>
    /// <returns>The alignment; 0 when it has none.</returns>
    internal readonly int GetAlignment(int index)
    {
        return this.alignments is null ? 0 : this.alignments[index];
    }

    /// <summary>
    /// Gets the parts of this interpolated string, for <see cref="MsgIdShape"/>.
    /// </summary>
    /// <returns>The parts.</returns>
    internal readonly List<MsgIdPart> GetParts()
    {
        var parts = new List<MsgIdPart>((2 * this.holeCount) + 1);
        var slots = this.slots!;
        var capacity = this.capacity;
        for (var gap = 0; gap <= this.holeCount; gap++)
        {
            if (slots[(3 * capacity) + gap] is string literal)
            {
                parts.Add(MsgIdPart.Literal(literal));
            }

            if (gap < this.holeCount)
            {
                parts.Add(MsgIdPart.Hole((string?)slots[capacity + gap], this.GetAlignment(gap), (string?)slots[(2 * capacity) + gap]));
            }
        }

        return parts;
    }

    /// <summary>
    /// Builds the numbered composite format of this interpolated string: <c>{index[,alignment][:format]}</c> per hole, numbered from 0 in
    /// order, and literal braces doubled.
    /// </summary>
    /// <returns>The numbered format.</returns>
    internal readonly string BuildNumberedFormat()
    {
        var builder = new StringBuilder();
        var slots = this.slots!;
        var capacity = this.capacity;
        for (var gap = 0; gap <= this.holeCount; gap++)
        {
            if (slots[(3 * capacity) + gap] is string literal)
            {
                foreach (var character in literal)
                {
                    builder.Append(character);
                    if (character == '{' || character == '}')
                    {
                        builder.Append(character);
                    }
                }
            }

            if (gap < this.holeCount)
            {
                builder.Append('{').Append(gap.ToString(CultureInfo.InvariantCulture));
                var alignment = this.GetAlignment(gap);
                if (alignment != 0)
                {
                    builder.Append(',').Append(alignment.ToString(CultureInfo.InvariantCulture));
                }

                if (slots[(2 * capacity) + gap] is string format)
                {
                    builder.Append(':').Append(format);
                }

                builder.Append('}');
            }
        }

        return builder.ToString();
    }

    private readonly object?[] GetSlots()
    {
        return this.slots ?? throw new InvalidOperationException("Only a LocalizeFormat created for an interpolated string can be appended to.");
    }

    private void AppendHole(object? value, int alignment, string? format, string? expression)
    {
        this.GetSlots();
        if (this.holeCount == this.capacity)
        {
            this.Grow();
        }

        var capacity = this.capacity;
        var slots = this.slots!;
        var hole = this.holeCount;
        slots[hole] = value;
        slots[capacity + hole] = expression;
        slots[(2 * capacity) + hole] = format;
        if (alignment != 0)
        {
            (this.alignments ??= new int[capacity])[hole] = alignment;
        }

        this.holeCount = hole + 1;
    }

    /// <summary>
    /// Doubles the slots, for a handler that is given more holes than the compiler announced.
    /// </summary>
    private void Grow()
    {
        var oldCapacity = this.capacity;
        var newCapacity = Math.Max(4, oldCapacity * 2);
        var oldSlots = this.slots!;
        var newSlots = new object?[(4 * newCapacity) + 1];
        Array.Copy(oldSlots, 0, newSlots, 0, oldCapacity);
        Array.Copy(oldSlots, oldCapacity, newSlots, newCapacity, oldCapacity);
        Array.Copy(oldSlots, 2 * oldCapacity, newSlots, 2 * newCapacity, oldCapacity);
        Array.Copy(oldSlots, 3 * oldCapacity, newSlots, 3 * newCapacity, oldCapacity + 1);
        if (this.alignments != null)
        {
            Array.Resize(ref this.alignments, newCapacity);
        }

        this.slots = newSlots;
        this.capacity = newCapacity;
    }
}
