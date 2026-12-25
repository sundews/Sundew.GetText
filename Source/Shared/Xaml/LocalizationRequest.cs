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
/// <remarks>
/// A {sgt:Localize} with a Converter converts its Value here, with the culture of the manager, so every refresh after a language change
/// converts it again.
/// </remarks>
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
    /// <param name="conversion">The Converter of the Value, or <see langword="null"/>.</param>
    public LocalizationRequest(string domain, string? context, string text, string? pluralText, string? countName, string? nullText = null, XamlValueConversion? conversion = null)
    {
        this.Domain = domain;
        this.Context = string.IsNullOrEmpty(context) ? null : context;
        this.Text = text ?? string.Empty;
        this.PluralText = pluralText;
        this.CountName = string.IsNullOrEmpty(countName) ? null : countName;
        this.NullText = string.IsNullOrEmpty(nullText) ? null : nullText;
        this.Conversion = conversion;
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

    /// <summary>
    /// Gets the Converter of the Value, or <see langword="null"/>: it maps the Value to the text to translate before the Value is shown.
    /// </summary>
    public XamlValueConversion? Conversion { get; }

    /// <summary>Gets a value indicating whether this is a plural.</summary>
    public bool IsPlural => this.PluralText != null;

    /// <summary>
    /// Translates in the manager's current language, which also formats with its culture; never throws. A Value that is shown (the text is
    /// empty, or <c>{0}</c> takes it) is converted by <see cref="Conversion"/> with the manager's culture first; a
    /// <see cref="LocalizableText"/> Value is translated in its own domain and context, a live text shows its current text and is never
    /// looked up.
    /// </summary>
    /// <param name="manager">The manager.</param>
    /// <param name="input">The element's values.</param>
    /// <param name="entry">The names derived for the text in its XAML file, or <see langword="null"/>.</param>
    /// <param name="shown">Records each live text the translation shows (the Value, the Converter's result or an argument) with the text
    /// it showed, so the caller can follow it; <see langword="null"/> to record nothing.</param>
    /// <returns>The translation.</returns>
    public string Translate(LocalizationManager manager, ArgumentInput input, ArgumentNameEntry? entry, LiveTextCollector? shown = null)
    {
        try
        {
            if (this.Text.Length == 0)
            {
                return this.TranslateValue(manager, this.ConvertValue(manager, input), shown);
            }

            var names = LocalizationManager.GetArgumentNames(this.Text, this.PluralText);
            if (this.PluralText is null)
            {
                if (names.Count == 0)
                {
                    return manager.GetFormattedString(this.Domain, this.Context, this.Text, Array.Empty<object?>());
                }

                var singularArguments = ArgumentAssembler.Assemble(names, this.PrepareValue(manager, names, input, entry, shown), entry);
                shown?.ShowArguments(singularArguments);
                return manager.GetFormattedString(this.Domain, this.Context, this.Text, singularArguments);
            }

            var arguments = names.Count == 0 ? Array.Empty<object?>() : ArgumentAssembler.Assemble(names, input, entry);
            if (!this.TryGetCount(names, arguments, input, entry, out var count))
            {
                // No count (not set, not bound yet, null, or not a whole number) shows nothing, as a binding to null does, or the NullText.
                return this.TranslateNullText(manager);
            }

            // A numbered plural such as {0} files whose arguments are not set is formatted with the count, as the core does.
            if (IsUnsetNumbered(names, arguments))
            {
                return manager.GetFormattedPluralString(this.Domain, this.Context, this.Text, this.PluralText, count, Array.Empty<object?>());
            }

            shown?.ShowArguments(arguments);
            return manager.GetFormattedPluralString(this.Domain, this.Context, this.Text, this.PluralText, count, arguments);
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
            + (this.Context is null ? string.Empty : ", Context=" + this.Context) + ", Domain=" + this.Domain
            + (this.Conversion is null ? string.Empty : ", Converter=" + this.Conversion) + "}";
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

    private static object? PrepareArgument(LocalizationManager manager, object? value, LiveTextCollector? shown)
    {
        // As {0}: a marked text is translated in its own domain and context, a live text gives its current text (recorded, so it is
        // followed); anything else is formatted by the core, which translates an enum and shows a string as written.
        return value switch
        {
            LocalizableText { Id: null } => null,
            LocalizableText text => manager.GetString(text),
            ILocalized live => shown is null ? live.Text : shown.Show(live),
            _ => value,
        };
    }

    private object? ConvertValue(LocalizationManager manager, ArgumentInput input)
    {
        // Only a set and resolved Value is converted: one that is not bound yet shows nothing, as without a converter.
        var conversion = this.Conversion;
        if (conversion is null || !input.HasValue)
        {
            return input.Value;
        }

        try
        {
            var converted = conversion.Convert(input.Value, manager.Culture, out var error);
            if (error != null)
            {
                this.TraceConverterError(conversion, "returned the error", error, converted is null ? "the value shows as nothing" : "the value it returned with the error is shown");
            }

            return converted;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            this.TraceConverterError(conversion, "threw", exception, "the value shows as nothing");
            return null;
        }
    }

    private void TraceConverterError(XamlValueConversion conversion, string verb, Exception error, string consequence)
    {
        // Once: the converter is called again for every change of the value, and for every element that shows the text, such as the rows of a list.
        if (ConverterErrors.IsFirst(conversion.Converter, this, error))
        {
            Trace.TraceWarning($"Sundew.GetText: the Converter {conversion} of {this} {verb} {error.GetType().Name}: {error.Message}; {consequence}. The same kind of error of this converter and text is not traced again.");
        }
    }

    private ArgumentInput PrepareValue(LocalizationManager manager, System.Collections.Generic.IReadOnlyList<string> names, ArgumentInput input, ArgumentNameEntry? entry, LiveTextCollector? shown)
    {
        // The Value is converted and prepared only where {0} takes it, so a converter is not called for a Value that is not shown.
        return input.HasValue && ArgumentAssembler.TakesValue(names, input, entry) ? input.WithValue(PrepareArgument(manager, this.ConvertValue(manager, input), shown)) : input;
    }

    private string TranslateValue(LocalizationManager manager, object? value, LiveTextCollector? shown)
    {
        return value switch
        {
            null => string.Empty,
            LocalizableText { Id: null } => string.Empty,
            LocalizableText text => manager.GetString(text),
            ILocalized live => shown is null ? live.Text : shown.Show(live),
            Enum enumValue => manager.GetEnumString(enumValue, this.Context),
            string text when text.Length == 0 => string.Empty,
            string text => manager.GetFormattedString(this.Domain, this.Context, text, Array.Empty<object?>()),
            IFormattable formattable => formattable.ToString(null, manager.Culture),
            _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty,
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
