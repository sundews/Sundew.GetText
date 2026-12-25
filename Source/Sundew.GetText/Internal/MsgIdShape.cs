// --------------------------------------------------------------------------------------------------------------------
// <copyright file="MsgIdShape.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>
/// The msgid rule of the C# shorthand (<c>L</c>, <c>LC</c>, <c>LN</c> and <c>LNC</c>): the named msgid of an interpolated string, its
/// arguments and the indexed format that shows it untranslated. Shared with the generator, so build time and run time agree.
/// </summary>
/// <remarks>
/// <para>
/// Each hole is named by <see cref="HoleNames.Derive(string?)"/>: <c>L($"{done} of {total} files")</c> has the msgid
/// <c>{done} of {total} files</c>. Alignment and format stay in the code and are not in the msgid: <c>L($"{size,10:N1} MB")</c> has the
/// msgid <c>{size} MB</c>, and the indexed format <c>{0,10:N1} MB</c>. Literal braces are doubled.
/// </para>
/// <para>
/// The arguments are the distinct holes in order of first appearance. Name paths with the same name, the same cast to a built-in integral
/// type (<see cref="HoleNames.Derive(string?, out string?)"/>, normalized, or none in both), the same alignment and the same format are one
/// argument, whose value is the first hole's: <c>$"{this.total} of {total}"</c>, <c>{total!}</c> and <c>{total}</c>, <c>{a?.B}</c> and
/// <c>{a.B}</c>, and <c>{(int)r}</c> and <c>{( int )r}</c> each have one argument, and the msgid <c>{total} of {total}</c>. The runtime
/// sees only texts, so it cannot tell that <c>this.n</c> and <c>n</c> bind different values (a local or parameter shadowing a field) or
/// that <c>base.Name</c> and <c>Name</c> call different members; the analyzer checks the symbols and reports such holes (SGT0009). A
/// name path is taken to read the same value each time: a property with a side effect, such as <c>{Next}</c> and <c>{this.Next}</c>, is
/// one argument and shows the first value read.
/// </para>
/// <para>
/// A hole without a name is named by its argument index, such as <c>{0}</c>, and so is a hole whose name an earlier argument has with
/// another cast (<see cref="MsgIdFallbackReason.NameWithAnotherCast"/>: <c>{(int)ratio}</c> and <c>{ratio}</c> are two arguments, since
/// the cast may give another value) or with another alignment or format (<see cref="MsgIdFallbackReason.NameWithAnotherFormat"/>). A later
/// hole written like such a hole is the same argument and has the same index.
/// </para>
/// <para>
/// A hole that is not a name path, such as <c>{i++}</c> or <c>{Next()}</c>, may have a side effect or another value each time, so it is
/// never merged with an earlier hole of the same text: <c>$"{Next()} and {Next()}"</c> has two arguments, <c>{0} and {1}</c>, as string
/// interpolation shows two values. A hole of the singular text of a plural may still be an argument of the plural text written alike,
/// once per text, because only one of the two texts is shown.
/// </para>
/// <para>
/// A plural is read msgid_plural first, then msgid, in one argument list: the argument index of a name is the order in which the names
/// first appear in msgid_plural and then in msgid, as <see cref="NamedHoles.GetArgumentNames"/> reads them from the msgids.
/// </para>
/// </remarks>
internal sealed class MsgIdShape
{
    /// <summary>
    /// The number of arguments, from the first, that can hold the count of a plural: <see cref="FindCountArguments"/> keeps them in a
    /// <see cref="ulong"/>.
    /// </summary>
    public const int MaximumCountArguments = 64;

    private readonly string?[] derivedNames;

    // The last count text whose name is not the text itself, with its name, so that a plural created again with the same count text (the
    // same constant string) does not derive the name again. Replaced as a whole, so threads read a consistent pair.
    private CountName? lastCountName;

    private MsgIdShape(Text text, Text? pluralText, Arguments arguments)
    {
        this.derivedNames = arguments.DerivedNames.ToArray();
        this.MsgId = text.MsgId;
        this.IndexedFormat = text.IndexedFormat;
        this.PluralMsgId = pluralText?.MsgId;
        this.PluralIndexedFormat = pluralText?.IndexedFormat;
        this.Names = arguments.Names.ToArray();
        this.Suffixes = arguments.Suffixes.ToArray();
        this.Expressions = arguments.Expressions.ToArray();
        this.Sources = arguments.Sources.ToArray();
        this.HoleArguments = (pluralText ?? text).HoleArguments;
        this.SingularHoleArguments = pluralText is null ? System.Array.Empty<int>() : text.HoleArguments;
        this.Fallbacks = arguments.Fallbacks.ToArray();
        this.IsNumbered = NamedHoles.IsNumbered(this.Names);
    }

    /// <summary>
    /// Gets the msgid; the singular one of a plural.
    /// </summary>
    public string MsgId { get; }

    /// <summary>
    /// Gets the msgid_plural of a plural, or <see langword="null"/>.
    /// </summary>
    public string? PluralMsgId { get; }

    /// <summary>
    /// Gets the indexed composite format of <see cref="MsgId"/>, with the code's alignment and format, which shows it untranslated.
    /// </summary>
    public string IndexedFormat { get; }

    /// <summary>
    /// Gets the indexed composite format of <see cref="PluralMsgId"/>, or <see langword="null"/>.
    /// </summary>
    public string? PluralIndexedFormat { get; }

    /// <summary>
    /// Gets the name of each argument, in argument order.
    /// </summary>
    public string[] Names { get; }

    /// <summary>
    /// Gets the code's alignment and format of each argument, such as <c>,10:N1</c>; empty when it has none.
    /// </summary>
    public string[] Suffixes { get; }

    /// <summary>
    /// Gets the source text of the expression of each argument's first hole.
    /// </summary>
    public string?[] Expressions { get; }

    /// <summary>
    /// Gets the hole each argument's value comes from: the index of its first hole in the plural text of a plural (or in the only text),
    /// or the complement (<c>~index</c>) of its first hole in the singular text of a plural.
    /// </summary>
    public int[] Sources { get; }

    /// <summary>
    /// Gets the argument of each hole of the plural text of a plural, or of the only text.
    /// </summary>
    public int[] HoleArguments { get; }

    /// <summary>
    /// Gets the argument of each hole of the singular text of a plural; empty otherwise.
    /// </summary>
    public int[] SingularHoleArguments { get; }

    /// <summary>
    /// Gets the holes named by their argument index.
    /// </summary>
    public MsgIdFallback[] Fallbacks { get; }

    /// <summary>
    /// Gets a value indicating whether every argument is named by its index (or there is none), which makes the msgid a legacy numbered one.
    /// </summary>
    public bool IsNumbered { get; }

    /// <summary>
    /// Gets the number of arguments.
    /// </summary>
    public int ArgumentCount => this.Names.Length;

    /// <summary>
    /// Creates the shape of an interpolated text.
    /// </summary>
    /// <param name="parts">The parts of the text.</param>
    /// <returns>The shape.</returns>
    public static MsgIdShape Create(IReadOnlyList<MsgIdPart> parts)
    {
        var arguments = new Arguments();
        return new MsgIdShape(arguments.Add(parts, false), null, arguments);
    }

    /// <summary>
    /// Creates the shape of an interpolated plural.
    /// </summary>
    /// <param name="pluralParts">The parts of the plural text (msgid_plural).</param>
    /// <param name="singularParts">The parts of the singular text (msgid).</param>
    /// <returns>The shape.</returns>
    public static MsgIdShape CreatePlural(IReadOnlyList<MsgIdPart> pluralParts, IReadOnlyList<MsgIdPart> singularParts)
    {
        var arguments = new Arguments();
        var pluralText = arguments.Add(pluralParts, false);
        return new MsgIdShape(arguments.Add(singularParts, true), pluralText, arguments);
    }

    /// <summary>
    /// Creates the shape of a plural with an interpolated plural text and a constant singular text, which is a msgid as written.
    /// </summary>
    /// <param name="pluralParts">The parts of the plural text (msgid_plural).</param>
    /// <param name="singularMsgId">The singular text (msgid); its holes add no arguments, since they have no values.</param>
    /// <returns>The shape.</returns>
    public static MsgIdShape CreatePlural(IReadOnlyList<MsgIdPart> pluralParts, string singularMsgId)
    {
        var arguments = new Arguments();
        var pluralText = arguments.Add(pluralParts, false);
        var names = arguments.Names;

        // The source text takes the code's formats only; a numbered one keeps the formats it writes, as any numbered source text does.
        var indexedFormat = (NamedHoles.IsNumbered(names)
            ? NamedHoles.TryConvert(singularMsgId, names, arguments.Suffixes, true)
            : NamedHoles.TryConvertWithCodeFormats(singularMsgId, names, arguments.Suffixes, false)) ?? singularMsgId;
        return new MsgIdShape(new Text(singularMsgId, indexedFormat, System.Array.Empty<int>()), pluralText, arguments);
    }

    /// <summary>
    /// Finds the arguments written like the count of a plural: bit <c>i</c> is set when the expression of argument <c>i</c> (<c>i</c> below
    /// <see cref="MaximumCountArguments"/>) matches the count's by <see cref="ExpressionText.Matches(string?, string?)"/>: the same name
    /// (so <c>this.n</c>, <c>n!</c> and <c>(int)n</c> match <c>n</c>) or the same text. The analyzer's SGT0004 and
    /// <c>LocalizedPlural.Count</c> both use it; the analyzer also checks that a hole matched by name binds the count's value.
    /// </summary>
    /// <param name="countExpression">The source text of the count, or <see langword="null"/>.</param>
    /// <returns>The mask of the count's arguments; 0 when <paramref name="countExpression"/> is <see langword="null"/>.</returns>
    public ulong FindCountArguments(string? countExpression)
    {
        if (countExpression is null)
        {
            return 0;
        }

        var expressions = this.Expressions;
        var countName = this.GetCountName(countExpression);
        ulong mask = 0;
        var count = System.Math.Min(expressions.Length, MaximumCountArguments);
        for (var argument = 0; argument < count; argument++)
        {
            if (ExpressionText.Matches(expressions[argument], this.derivedNames[argument], countExpression, countName))
            {
                mask |= 1UL << argument;
            }
        }

        return mask;
    }

    private static void AppendEscaped(StringBuilder builder, string literal)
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

    private static string GetSuffix(int alignment, string? format)
    {
        if (alignment == 0 && format is null)
        {
            return string.Empty;
        }

        var suffix = alignment == 0 ? string.Empty : "," + alignment.ToString(CultureInfo.InvariantCulture);
        return format is null ? suffix : suffix + ":" + format;
    }

    private string? GetCountName(string countExpression)
    {
        var last = this.lastCountName;
        if (last is not null && ReferenceEquals(last.Expression, countExpression))
        {
            return last.Name;
        }

        var name = HoleNames.Derive(countExpression);
        if (!ReferenceEquals(name, countExpression))
        {
            this.lastCountName = new CountName(countExpression, name);
        }

        return name;
    }

    /// <summary>
    /// A count text and its name.
    /// </summary>
    private sealed class CountName
    {
        public CountName(string expression, string? name)
        {
            this.Expression = expression;
            this.Name = name;
        }

        public string Expression { get; }

        public string? Name { get; }
    }

    /// <summary>
    /// The msgid, the indexed format and the argument of each hole of one text.
    /// </summary>
    private sealed class Text
    {
        public Text(string msgId, string indexedFormat, int[] holeArguments)
        {
            this.MsgId = msgId;
            this.IndexedFormat = indexedFormat;
            this.HoleArguments = holeArguments;
        }

        public string MsgId { get; }

        public string IndexedFormat { get; }

        public int[] HoleArguments { get; }
    }

    /// <summary>
    /// The arguments of one or two texts, collected in order of first appearance.
    /// </summary>
    private sealed class Arguments
    {
        private readonly List<int> alignments = new List<int>();
        private readonly List<string?> formats = new List<string?>();
        private readonly List<string?> casts = new List<string?>();

        public List<string> Names { get; } = new List<string>();

        public List<string?> DerivedNames { get; } = new List<string?>();

        public List<string> Suffixes { get; } = new List<string>();

        public List<string?> Expressions { get; } = new List<string?>();

        public List<int> Sources { get; } = new List<int>();

        public List<MsgIdFallback> Fallbacks { get; } = new List<MsgIdFallback>();

        public Text Add(IReadOnlyList<MsgIdPart> parts, bool isSingular)
        {
            var msgId = new StringBuilder();
            var indexedFormat = new StringBuilder();
            var holeArguments = new List<int>();
            for (var i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                if (!part.IsHole)
                {
                    AppendEscaped(msgId, part.Text ?? string.Empty);
                    AppendEscaped(indexedFormat, part.Text ?? string.Empty);
                    continue;
                }

                var argument = this.Add(part, holeArguments, isSingular);
                holeArguments.Add(argument);
                msgId.Append('{').Append(this.Names[argument]).Append('}');
                indexedFormat.Append('{').Append(argument.ToString(CultureInfo.InvariantCulture)).Append(this.Suffixes[argument]).Append('}');
            }

            return new Text(msgId.ToString(), indexedFormat.ToString(), holeArguments.ToArray());
        }

        private int Add(MsgIdPart hole, List<int> textArguments, bool isSingular)
        {
            var holeIndex = textArguments.Count;
            var expression = hole.Text;
            var derivedName = HoleNames.Derive(expression, out var cast);
            for (var argument = 0; argument < this.Names.Count; argument++)
            {
                if (this.alignments[argument] != hole.Alignment || !string.Equals(this.formats[argument], hole.Format, System.StringComparison.Ordinal))
                {
                    continue;
                }

                if (derivedName != null
                    ? string.Equals(this.DerivedNames[argument], derivedName, System.StringComparison.Ordinal) && string.Equals(this.casts[argument], cast, System.StringComparison.Ordinal)
                    : isSingular && this.Sources[argument] >= 0 && !textArguments.Contains(argument) && ExpressionText.IsSameValue(this.Expressions[argument], expression))
                {
                    // A name path is one argument wherever it is written with the same name and cast, however the path is written (this.,
                    // base., !, ?. or whitespace); any other expression is evaluated for each hole, so it is merged only with a hole of the
                    // plural text written alike, once.
                    return argument;
                }
            }

            var index = this.Names.Count;
            var name = derivedName;
            var reason = MsgIdFallbackReason.NotANamePath;
            if (name != null)
            {
                var existing = this.Names.IndexOf(name);
                if (existing >= 0)
                {
                    reason = string.Equals(this.casts[existing], cast, System.StringComparison.Ordinal) ? MsgIdFallbackReason.NameWithAnotherFormat : MsgIdFallbackReason.NameWithAnotherCast;
                    name = null;
                }
            }

            if (name is null)
            {
                name = index.ToString(CultureInfo.InvariantCulture);
                this.Fallbacks.Add(new MsgIdFallback(holeIndex, isSingular, expression, index, reason));
            }

            this.Names.Add(name);
            this.DerivedNames.Add(derivedName);
            this.Suffixes.Add(GetSuffix(hole.Alignment, hole.Format));
            this.Expressions.Add(expression);
            this.Sources.Add(isSingular ? ~holeIndex : holeIndex);
            this.alignments.Add(hole.Alignment);
            this.formats.Add(hole.Format);
            this.casts.Add(cast);
            return index;
        }
    }
}
