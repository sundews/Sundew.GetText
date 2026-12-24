// --------------------------------------------------------------------------------------------------------------------
// <copyright file="PluralExtension.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Markup;
using Sundew.GetText.Internal;

/// <summary>
/// Translates a plural in XAML in the language of <see cref="LocalizationManager.Current"/> when the XAML is loaded, and keeps the target
/// property live:
/// <c>{sgt:Plural Text='One file', PluralText='{FileCount} files'}</c> with
/// <c>sgt:Localizations.Count="{x:Bind ViewModel.FileCount, Mode=OneWay}"</c>.
/// </summary>
/// <remarks>
/// The count is <see cref="Localizations.CountProperty"/>, or the argument <see cref="Count"/> names:
/// <c>{sgt:Plural Text='{Done} of {Total} file', PluralText='{Done} of {Total} files', Count=Total}</c>. A plural without holes is
/// formatted with the count as <c>{0}</c>. While the count is not set, not bound yet, null or not a whole number, the plural shows nothing,
/// as a binding to null does, or its <see cref="NullText"/>. The domain is chosen as for <see cref="LocalizeExtension"/>.
/// </remarks>
[MarkupExtensionReturnType(ReturnType = typeof(object))]
public partial class PluralExtension : MarkupExtension
{
    /// <summary>
    /// Gets or sets the singular text (msgid).
    /// </summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the plural text (msgid_plural).
    /// </summary>
    public string PluralText { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the context (msgctxt), or <see langword="null"/>.
    /// </summary>
    public string? Context { get; set; }

    /// <summary>
    /// Gets or sets the catalog domain, overriding the assembly's.
    /// </summary>
    public string? Domain { get; set; }

    /// <summary>
    /// Gets or sets the name of the argument that holds the count, such as <c>Total</c> for <c>{Total}</c>; <see langword="null"/> for
    /// <see cref="Localizations.CountProperty"/>.
    /// </summary>
    public string? Count { get; set; }

    /// <summary>
    /// Gets or sets the text (msgid) shown while the count is not set, not bound yet, null or not a whole number, such as
    /// <c>NullText='No files yet'</c>; <see langword="null"/> shows nothing. It is translated as a plain text with <see cref="Domain"/> and
    /// <see cref="Context"/>, and it is not formatted: there is no count to show.
    /// </summary>
    public string? NullText { get; set; }

    /// <summary>
    /// Gets the catalog domain of the library whose XAML uses the extension: the generated per-library subclass returns it.
    /// </summary>
    protected virtual string? AssemblyDomain => null;

    /// <summary>
    /// Gets the name of the library whose XAML uses the extension: the generated per-library subclass returns it, so a theme dictionary
    /// recognised by its keys is only taken for that library's own Generic.xaml (a lookalike dictionary loaded by XamlReader.Load with
    /// {sgt:Localize} is not); <see langword="null"/> is the application.
    /// </summary>
    protected virtual string? XamlAssemblyName => null;

    /// <inheritdoc/>
    protected override object ProvideValue()
    {
        return XamlProvider.OneShot(this.CreateRequest(), LocalizationManager.Current);
    }

    /// <inheritdoc/>
    protected override object ProvideValue(IXamlServiceProvider serviceProvider)
    {
        return serviceProvider is null ? this.ProvideValue() : XamlProvider.Provide(this.CreateRequest(), serviceProvider, this.XamlAssemblyName);
    }

    private LocalizationRequest CreateRequest()
    {
        return new LocalizationRequest(LocalizeExtension.ResolveDomain(this.Domain, this.AssemblyDomain), this.Context, this.Text, this.PluralText ?? string.Empty, this.Count, this.NullText);
    }
}
