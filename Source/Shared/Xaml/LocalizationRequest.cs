// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationRequest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Diagnostics;
using System.Globalization;

/// <summary>
/// What one {sgt:Localize} or {sgt:Plural} usage translates, on WinUI, WPF and Avalonia: free of any UI framework, so the translation
/// rules can be tested without a UI thread.
/// </summary>
internal sealed class LocalizationRequest
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizationRequest"/> class.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="context">The context (msgctxt), or <see langword="null"/>.</param>
    /// <param name="text">The msgid; empty to translate the Value.</param>
    /// <param name="pluralText">The msgid_plural of a plural, else <see langword="null"/>.</param>
    /// <param name="countName">The name of the argument a plural is counted by (<c>Count=Total</c>), or <see langword="null"/> for the Count.</param>
    /// <param name="nullText">The text (msgid) a plural shows while its count is not set, null or not a whole number, or <see langword="null"/> to show nothing.</param>
    public LocalizationRequest(string domain, string? context, string text, string? pluralText, string? countName, string? nullText = null)
    {
        this.Domain = domain;
        this.Context = string.IsNullOrEmpty(context) ? null : context;
        this.Text = text ?? string.Empty;
        this.PluralText = pluralText;
        this.CountName = string.IsNullOrEmpty(countName) ? null : countName;
        this.NullText = string.IsNullOrEmpty(nullText) ? null : nullText;
    }

    /// <summary>Gets the catalog domain.</summary>
    public string Domain { get; }

    /// <summary>Gets the context (msgctxt), or <see langword="null"/>.</summary>
    public string? Context { get; }

    /// <summary>Gets the msgid; empty to translate the Value.</summary>
    public string Text { get; }

    /// <summary>Gets the msgid_plural of a plural, else <see langword="null"/>.</summary>
    public string? PluralText { get; }

    /// <summary>Gets the name of the argument a plural is counted by, or <see langword="null"/>.</summary>
    public string? CountName { get; }

    /// <summary>
    /// Gets the text (msgid) a plural shows while its count is not set, null or not a whole number, translated as a plain text in
    /// <see cref="Domain"/> and <see cref="Context"/>; <see langword="null"/> to show nothing, as a binding to null does.
    /// </summary>
    public string? NullText { get; }

    /// <summary>Gets a value indicating whether this is a plural.</summary>
    public bool IsPlural => this.PluralText != null;

    /// <summary>
    /// Translates in the manager's current language, which also formats with its culture; never throws.
    /// </summary>
    /// <param name="manager">The manager.</param>
    /// <param name="input">The element's values.</param>
    /// <param name="entry">The names derived for the text in its XAML file, or <see langword="null"/>.</param>
    /// <returns>The translation.</returns>
    public string Translate(LocalizationManager manager, ArgumentInput input, ArgumentNameEntry? entry)
    {
        try
        {
            if (this.Text.Length == 0)
            {
                return this.TranslateValue(manager, input);
            }

            var names = LocalizationManager.GetArgumentNames(this.Text, this.PluralText);
            if (this.PluralText is null)
            {
                return names.Count == 0
                    ? manager.GetFormattedString(this.Domain, this.Context, this.Text, Array.Empty<object?>())
                    : manager.GetFormattedString(this.Domain, this.Context, this.Text, ArgumentAssembler.Assemble(names, input, entry));
            }

            var arguments = names.Count == 0 ? Array.Empty<object?>() : ArgumentAssembler.Assemble(names, input, entry);
            if (!this.TryGetCount(names, arguments, input, entry, out var count))
            {
                // No count (not set, not bound yet, null, or not a whole number) shows nothing, as a binding to null does, or the NullText.
                return this.TranslateNullText(manager);
            }

            // A numbered plural such as {0} files whose arguments are not set is formatted with the count, as the core does.
            return manager.GetFormattedPluralString(this.Domain, this.Context, this.Text, this.PluralText, count, IsUnsetNumbered(names, arguments) ? Array.Empty<object?>() : arguments);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Also a value whose ToString throws: WinUI would turn it into a generic XamlParseException at load.
            Trace.TraceWarning($"Sundew.GetText: \"{this.Text}\" could not be translated: {exception.GetType().Name}: {exception.Message}");
            return this.Text;
        }
    }

    /// <summary>
    /// Returns a description for diagnostics.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return (this.IsPlural ? "{Plural Text='" + this.Text + "', PluralText='" + this.PluralText + "'" : "{Localize Text='" + this.Text + "'")
            + (this.NullText is null ? string.Empty : ", NullText='" + this.NullText + "'")
            + (this.Context is null ? string.Empty : ", Context=" + this.Context) + ", Domain=" + this.Domain + "}";
    }

    private string TranslateNullText(LocalizationManager manager)
    {
        // A plain msgid: never formatted, as there is no count to show; an empty translation falls back to the msgid, as in gettext.
        var nullText = this.NullText;
        if (nullText is null)
        {
            return string.Empty;
        }

        return this.Context is null ? manager.GetString(this.Domain, nullText) : manager.GetParticularString(this.Domain, this.Context, nullText);
    }

    private string TranslateValue(LocalizationManager manager, ArgumentInput input)
    {
        return input.Value switch
        {
            null => string.Empty,
            Enum value => manager.GetEnumString(value, this.Context),
            string text when text.Length == 0 => string.Empty,
            string text => manager.GetFormattedString(this.Domain, this.Context, text, Array.Empty<object?>()),
            IFormattable formattable => formattable.ToString(null, manager.Culture),
            var value => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty,
        };
    }

    private static bool IsUnsetNumbered(System.Collections.Generic.IReadOnlyList<string> names, object?[] arguments)
    {
        for (var index = 0; index < names.Count; index++)
        {
            if (arguments[index] != null || names[index].Length == 0 || !char.IsDigit(names[index][0]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsRawHole(string text, string name)
    {
        return text.Length == name.Length + 2 && text[0] == '{' && text[text.Length - 1] == '}' && string.CompareOrdinal(text, 1, name, 0, name.Length) == 0;
    }

    private bool TryGetCount(System.Collections.Generic.IReadOnlyList<string> names, object?[] arguments, ArgumentInput input, ArgumentNameEntry? entry, out long count)
    {
        count = 0;
        object? value;
        if (this.CountName != null)
        {
            var index = -1;
            for (var i = 0; i < names.Count; i++)
            {
                if (string.Equals(names[i], this.CountName, StringComparison.Ordinal))
                {
                    index = i;
                    break;
                }
            }

            value = index >= 0 ? arguments[index] : ArgumentAssembler.GetArgument(this.CountName, input, entry);
            if (value is string text && IsRawHole(text, this.CountName))
            {
                // No value has the name (ArgumentAssembler gives the raw hole): no count, like an unset one; the generators report it at
                // build time where they can (SGT3002), so it is not traced as a value that is not a whole number.
                return false;
            }
        }
        else
        {
            value = input.Count;
            if (!input.HasCount)
            {
                // Not a warning: ProvideValue runs before a binding ({x:Bind} on WinUI) sets the count, and SGT3011 reports a plural without one at
                // build time.
                return false;
            }
        }

        if (value is null)
        {
            // Not bound yet, or bound to null: no count, like an unset one.
            return false;
        }

        if (CountConverter.TryConvert(value, out count))
        {
            return true;
        }

        Trace.TraceWarning($"Sundew.GetText: the count of {this} is {value.GetType().FullName} '{value}', which is not a whole number in the range of a long; it shows {(this.NullText is null ? "nothing" : "its NullText")} until the count is such a number.");
        return false;
    }
}
