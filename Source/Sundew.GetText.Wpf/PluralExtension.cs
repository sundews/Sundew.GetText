// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralExtension.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Markup;
using Sundew.GetText.Internal;

/// <summary>
/// {sgt:Plural}: a text and its plural, chosen by a count in the language of <see cref="LocalizationManager.Current"/> when the XAML is
/// loaded, which follows a language change live.
/// </summary>
/// <remarks>
/// The count is <see cref="Count"/>: a binding, a number, or the name of an argument (<c>Count=Total</c>). It is required:
/// a plural without one is a build error (SGT3011) and shows its text untranslated. While the count is not bound yet, null or not a whole
/// number, the plural shows nothing, as a binding to null does, or its <see cref="NullText"/>.
/// </remarks>
[ContentProperty(nameof(Arguments))]
public class PluralExtension : MarkupExtension
{
    private readonly object?[] positional;
    private readonly BindingBase?[] properties = new BindingBase?[ArgumentInput.ArgumentCount];
    private BindingBase? count;
    private bool hasCount;

    // No MarkupExtensionReturnType: the result depends on the target. The Visual Studio XAML editor reports object as an error in the
    // content of sgt:Localize and sgt:Plural, and BindingBase as one on a property such as TextBlock.Text.

    /// <summary>
    /// Initializes a new instance of the <see cref="PluralExtension"/> class.
    /// </summary>
    public PluralExtension()
    {
        this.positional = Array.Empty<object?>();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PluralExtension"/> class.
    /// </summary>
    /// <param name="text">The text (msgid).</param>
    /// <param name="pluralText">The plural text (msgid_plural).</param>
    public PluralExtension(string text, string pluralText)
    {
        this.Text = text;
        this.PluralText = pluralText;
        this.positional = Array.Empty<object?>();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PluralExtension"/> class.
    /// </summary>
    /// <param name="text">The text (msgid).</param>
    /// <param name="pluralText">The plural text (msgid_plural).</param>
    /// <param name="argument0">Argument 0: a binding, an sgt:Arg or a constant.</param>
    public PluralExtension(string text, string pluralText, object? argument0)
    {
        this.Text = text;
        this.PluralText = pluralText;
        this.positional = new[] { argument0 };
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PluralExtension"/> class.
    /// </summary>
    /// <param name="text">The text (msgid).</param>
    /// <param name="pluralText">The plural text (msgid_plural).</param>
    /// <param name="argument0">Argument 0: a binding, an sgt:Arg or a constant.</param>
    /// <param name="argument1">Argument 1: a binding, an sgt:Arg or a constant.</param>
    public PluralExtension(string text, string pluralText, object? argument0, object? argument1)
    {
        this.Text = text;
        this.PluralText = pluralText;
        this.positional = new[] { argument0, argument1 };
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PluralExtension"/> class.
    /// </summary>
    /// <param name="text">The text (msgid).</param>
    /// <param name="pluralText">The plural text (msgid_plural).</param>
    /// <param name="argument0">Argument 0: a binding, an sgt:Arg or a constant.</param>
    /// <param name="argument1">Argument 1: a binding, an sgt:Arg or a constant.</param>
    /// <param name="argument2">Argument 2: a binding, an sgt:Arg or a constant.</param>
    public PluralExtension(string text, string pluralText, object? argument0, object? argument1, object? argument2)
    {
        this.Text = text;
        this.PluralText = pluralText;
        this.positional = new[] { argument0, argument1, argument2 };
    }

    /// <summary>
    /// Gets or sets the text (msgid).
    /// </summary>
    [ConstructorArgument("text")]
    public string? Text { get; set; }

    /// <summary>
    /// Gets or sets the plural text (msgid_plural).
    /// </summary>
    [ConstructorArgument("pluralText")]
    public string? PluralText { get; set; }

    /// <summary>
    /// Gets or sets the context (msgctxt).
    /// </summary>
    public string? Context { get; set; }

    /// <summary>
    /// Gets or sets the catalog domain, which overrides the domain of the XAML file's assembly.
    /// </summary>
    public string? Domain { get; set; }

    /// <summary>
    /// Gets or sets the text (msgid) shown while the count is not bound yet, null or not a whole number, such as
    /// <c>NullText='No files yet'</c>; <see langword="null"/> shows nothing. It is translated as a plain text with <see cref="Domain"/> and
    /// <see cref="Context"/>, and it is not formatted: there is no count to show.
    /// </summary>
    public string? NullText { get; set; }

    /// <summary>
    /// Gets or sets the count: a binding, a number, or the name of an argument (<c>Count=Total</c>). It is required.
    /// </summary>
    [TypeConverter(typeof(CountBindingConverter))]
    public BindingBase? Count
    {
        get
        {
            return this.count;
        }

        set
        {
            this.count = value;
            this.hasCount = true;
        }
    }

    /// <summary>
    /// Gets or sets argument 0: a binding, an sgt:Arg or a constant such as <c>Argument0=Carol</c>.
    /// </summary>
    [TypeConverter(typeof(ConstantBindingConverter))]
    public BindingBase? Argument0
    {
        get => this.properties[0];
        set => this.properties[0] = value;
    }

    /// <summary>
    /// Gets or sets argument 1: a binding, an sgt:Arg or a constant such as <c>Argument1=Carol</c>.
    /// </summary>
    [TypeConverter(typeof(ConstantBindingConverter))]
    public BindingBase? Argument1
    {
        get => this.properties[1];
        set => this.properties[1] = value;
    }

    /// <summary>
    /// Gets or sets argument 2: a binding, an sgt:Arg or a constant such as <c>Argument2=Carol</c>.
    /// </summary>
    [TypeConverter(typeof(ConstantBindingConverter))]
    public BindingBase? Argument2
    {
        get => this.properties[2];
        set => this.properties[2] = value;
    }

    /// <summary>
    /// Gets or sets argument 3: a binding, an sgt:Arg or a constant such as <c>Argument3=Carol</c>.
    /// </summary>
    [TypeConverter(typeof(ConstantBindingConverter))]
    public BindingBase? Argument3
    {
        get => this.properties[3];
        set => this.properties[3] = value;
    }

    /// <summary>
    /// Gets or sets argument 4: a binding, an sgt:Arg or a constant such as <c>Argument4=Carol</c>.
    /// </summary>
    [TypeConverter(typeof(ConstantBindingConverter))]
    public BindingBase? Argument4
    {
        get => this.properties[4];
        set => this.properties[4] = value;
    }

    /// <summary>
    /// Gets or sets argument 5: a binding, an sgt:Arg or a constant such as <c>Argument5=Carol</c>.
    /// </summary>
    [TypeConverter(typeof(ConstantBindingConverter))]
    public BindingBase? Argument5
    {
        get => this.properties[5];
        set => this.properties[5] = value;
    }

    /// <summary>
    /// Gets or sets argument 6: a binding, an sgt:Arg or a constant such as <c>Argument6=Carol</c>.
    /// </summary>
    [TypeConverter(typeof(ConstantBindingConverter))]
    public BindingBase? Argument6
    {
        get => this.properties[6];
        set => this.properties[6] = value;
    }

    /// <summary>
    /// Gets or sets argument 7: a binding, an sgt:Arg or a constant such as <c>Argument7=Carol</c>.
    /// </summary>
    [TypeConverter(typeof(ConstantBindingConverter))]
    public BindingBase? Argument7
    {
        get => this.properties[7];
        set => this.properties[7] = value;
    }

    /// <summary>
    /// Gets or sets argument 8: a binding, an sgt:Arg or a constant such as <c>Argument8=Carol</c>.
    /// </summary>
    [TypeConverter(typeof(ConstantBindingConverter))]
    public BindingBase? Argument8
    {
        get => this.properties[8];
        set => this.properties[8] = value;
    }

    /// <summary>
    /// Gets or sets argument 9: a binding, an sgt:Arg or a constant such as <c>Argument9=Carol</c>.
    /// </summary>
    [TypeConverter(typeof(ConstantBindingConverter))]
    public BindingBase? Argument9
    {
        get => this.properties[9];
        set => this.properties[9] = value;
    }

    /// <summary>
    /// Gets the arguments written as content, which follow the positional ones.
    /// </summary>
    public Collection<BindingBase> Arguments { get; } = new Collection<BindingBase>();

    /// <summary>
    /// Gets the catalog domain of the library whose XAML uses the extension: the <c>Plural</c> class the generator adds to a library
    /// (<c>{l:Plural}</c>) returns it; <see langword="null"/> for <c>{sgt:Plural}</c>.
    /// </summary>
    protected virtual string? AssemblyDomain => null;

    /// <inheritdoc/>
    public override object? ProvideValue(IServiceProvider serviceProvider)
    {
        return WpfLocalization.Provide(
            new ExtensionUsage(this, this.Text, this.PluralText, true, this.Context, this.Domain, this.AssemblyDomain, null, this.Count, this.positional, this.properties, this.Arguments, this.NullText) { HasCount = this.hasCount },
            serviceProvider);
    }
}
