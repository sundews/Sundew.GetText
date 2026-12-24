// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizeExtension.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using System.Collections.Generic;
using Avalonia.Data.Converters;
using Avalonia.Markup.Xaml;
using Avalonia.Metadata;
using Sundew.GetText.Internal;

/// <summary>
/// {sgt:Localize}: a text translated in the language of <see cref="LocalizationManager.Current"/> when the XAML is loaded (that is
/// <see cref="LocalizationManager.Default"/> unless it is loaded inside <see cref="LocalizationManager.Use"/>), which follows a language
/// change live.
/// </summary>
/// <remarks>
/// <para>Arguments are bindings, sgt:Arg or constants, given positionally (up to four), as ArgumentN or as content; a named hole such as
/// <c>{Who}</c> takes the argument whose binding path ends in <c>Who</c> or whose sgt:Arg is named <c>Who</c>. With <see cref="Value"/>
/// and no text, the value is translated: an enum through its enum texts with <see cref="Context"/>, a string as a msgid, a
/// <see cref="LocalizableText"/> in its own domain and context. <see cref="Converter"/> maps the Value to such a text first, again after each
/// language change. A live text (<see cref="ILocalized"/>) as the Value, as the converter's result or as an argument is already translated:
/// it is shown as its <see cref="ILocalized.Text"/>, never looked up, and followed, so the element changes when the live text does.</para>
/// <para>The catalog domain is <see cref="Domain"/>, else the assembly of the XAML file (its <c>avares://</c> URI), else the application's.
/// Compiled bindings (<c>x:DataType</c>) work under NativeAOT; a <c>{ReflectionBinding}</c> argument is empty there.</para>
/// </remarks>
public class LocalizeExtension : MarkupExtension
{
    private readonly object?[] positional;
    private readonly object?[] properties = new object?[ArgumentInput.ArgumentCount];

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizeExtension"/> class.
    /// </summary>
    public LocalizeExtension()
    {
        this.positional = Array.Empty<object?>();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizeExtension"/> class.
    /// </summary>
    /// <param name="text">The text (msgid).</param>
    public LocalizeExtension(string text)
    {
        this.Text = text;
        this.positional = Array.Empty<object?>();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizeExtension"/> class.
    /// </summary>
    /// <param name="text">The text (msgid).</param>
    /// <param name="argument0">Argument 0: a binding, an sgt:Arg or a constant.</param>
    public LocalizeExtension(string text, object? argument0)
    {
        this.Text = text;
        this.positional = new[] { argument0 };
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizeExtension"/> class.
    /// </summary>
    /// <param name="text">The text (msgid).</param>
    /// <param name="argument0">Argument 0: a binding, an sgt:Arg or a constant.</param>
    /// <param name="argument1">Argument 1: a binding, an sgt:Arg or a constant.</param>
    public LocalizeExtension(string text, object? argument0, object? argument1)
    {
        this.Text = text;
        this.positional = new[] { argument0, argument1 };
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizeExtension"/> class.
    /// </summary>
    /// <param name="text">The text (msgid).</param>
    /// <param name="argument0">Argument 0: a binding, an sgt:Arg or a constant.</param>
    /// <param name="argument1">Argument 1: a binding, an sgt:Arg or a constant.</param>
    /// <param name="argument2">Argument 2: a binding, an sgt:Arg or a constant.</param>
    public LocalizeExtension(string text, object? argument0, object? argument1, object? argument2)
    {
        this.Text = text;
        this.positional = new[] { argument0, argument1, argument2 };
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizeExtension"/> class.
    /// </summary>
    /// <param name="text">The text (msgid).</param>
    /// <param name="argument0">Argument 0: a binding, an sgt:Arg or a constant.</param>
    /// <param name="argument1">Argument 1: a binding, an sgt:Arg or a constant.</param>
    /// <param name="argument2">Argument 2: a binding, an sgt:Arg or a constant.</param>
    /// <param name="argument3">Argument 3: a binding, an sgt:Arg or a constant.</param>
    public LocalizeExtension(string text, object? argument0, object? argument1, object? argument2, object? argument3)
    {
        this.Text = text;
        this.positional = new[] { argument0, argument1, argument2, argument3 };
    }

    /// <summary>
    /// Gets or sets the text (msgid); empty to translate <see cref="Value"/>.
    /// </summary>
    public string? Text { get; set; }

    /// <summary>
    /// Gets or sets the context (msgctxt), also of an enum value.
    /// </summary>
    public string? Context { get; set; }

    /// <summary>
    /// Gets or sets the catalog domain, which overrides the domain of the XAML file's assembly.
    /// </summary>
    public string? Domain { get; set; }

    /// <summary>
    /// Gets or sets the value: translated when there is no text (an enum through its enum texts), else argument <c>{0}</c> when no
    /// argument 0 is set; with a <see cref="Converter"/>, its result. A live text (<see cref="ILocalized"/>) is shown as its
    /// <see cref="ILocalized.Text"/> and followed.
    /// </summary>
    public object? Value { get; set; }

    /// <summary>
    /// Gets or sets the converter that maps <see cref="Value"/> to the text to translate, such as a <see cref="LocalizableText"/> from the
    /// generated <c>Localizable(...)</c>, a string, an enum or a live text (shown as its text and followed); it translates nothing. It is
    /// called with the culture of the manager the text uses, again after each language change, and not without a Value.
    /// </summary>
    public IValueConverter? Converter { get; set; }

    /// <summary>
    /// Gets or sets the parameter passed to <see cref="Converter"/>.
    /// </summary>
    public object? ConverterParameter { get; set; }

    /// <summary>
    /// Gets or sets argument 0: a binding, an sgt:Arg or a constant such as <c>Argument0=Carol</c>.
    /// </summary>
    public object? Argument0
    {
        get => this.properties[0];
        set => this.properties[0] = value;
    }

    /// <summary>
    /// Gets or sets argument 1: a binding, an sgt:Arg or a constant such as <c>Argument1=Carol</c>.
    /// </summary>
    public object? Argument1
    {
        get => this.properties[1];
        set => this.properties[1] = value;
    }

    /// <summary>
    /// Gets or sets argument 2: a binding, an sgt:Arg or a constant such as <c>Argument2=Carol</c>.
    /// </summary>
    public object? Argument2
    {
        get => this.properties[2];
        set => this.properties[2] = value;
    }

    /// <summary>
    /// Gets or sets argument 3: a binding, an sgt:Arg or a constant such as <c>Argument3=Carol</c>.
    /// </summary>
    public object? Argument3
    {
        get => this.properties[3];
        set => this.properties[3] = value;
    }

    /// <summary>
    /// Gets or sets argument 4: a binding, an sgt:Arg or a constant such as <c>Argument4=Carol</c>.
    /// </summary>
    public object? Argument4
    {
        get => this.properties[4];
        set => this.properties[4] = value;
    }

    /// <summary>
    /// Gets or sets argument 5: a binding, an sgt:Arg or a constant such as <c>Argument5=Carol</c>.
    /// </summary>
    public object? Argument5
    {
        get => this.properties[5];
        set => this.properties[5] = value;
    }

    /// <summary>
    /// Gets or sets argument 6: a binding, an sgt:Arg or a constant such as <c>Argument6=Carol</c>.
    /// </summary>
    public object? Argument6
    {
        get => this.properties[6];
        set => this.properties[6] = value;
    }

    /// <summary>
    /// Gets or sets argument 7: a binding, an sgt:Arg or a constant such as <c>Argument7=Carol</c>.
    /// </summary>
    public object? Argument7
    {
        get => this.properties[7];
        set => this.properties[7] = value;
    }

    /// <summary>
    /// Gets or sets argument 8: a binding, an sgt:Arg or a constant such as <c>Argument8=Carol</c>.
    /// </summary>
    public object? Argument8
    {
        get => this.properties[8];
        set => this.properties[8] = value;
    }

    /// <summary>
    /// Gets or sets argument 9: a binding, an sgt:Arg or a constant such as <c>Argument9=Carol</c>.
    /// </summary>
    public object? Argument9
    {
        get => this.properties[9];
        set => this.properties[9] = value;
    }

    /// <summary>
    /// Gets the arguments written as content, which follow the positional ones.
    /// </summary>
    [Content]
    public List<object?> Arguments { get; } = new List<object?>();

    /// <summary>
    /// Gets the catalog domain of the library whose XAML uses the extension: the <c>Localize</c> class the generator adds to a library
    /// (<c>{l:Localize}</c>) returns it; <see langword="null"/> for <c>{sgt:Localize}</c>.
    /// </summary>
    protected virtual string? AssemblyDomain => null;

    /// <summary>
    /// Sets the domain of XAML whose assembly is not known; the generator calls it in applications.
    /// </summary>
    /// <param name="domain">The domain.</param>
    public static void SetApplicationDomain(string domain)
    {
        XamlDomain.SetApplicationDomain(domain);
    }

    /// <inheritdoc/>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return AvaloniaLocalization.Provide(
            new ExtensionUsage(this, this.Text, null, false, this.Context, this.Domain, this.AssemblyDomain, this.Value, null, this.positional, this.properties, this.Arguments)
            {
                Conversion = AvaloniaValueConversion.Create(this.Converter, this.ConverterParameter),
                HasConverterParameter = this.ConverterParameter != null,
            },
            serviceProvider);
    }
}
