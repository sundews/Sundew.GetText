// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizeExtension.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Sundew.GetText.Internal;

/// <summary>
/// Translates a text in XAML in the language of <see cref="LocalizationManager.Current"/> when the XAML is loaded (that is
/// <see cref="LocalizationManager.Default"/> unless it is loaded inside <see cref="LocalizationManager.Use"/>), and keeps the target property
/// live: <c>{sgt:Localize Text='Open file'}</c>, with <c>xmlns:sgt="using:Sundew.GetText"</c>.
/// </summary>
/// <remarks>
/// <para>
/// WinUI takes no positional arguments, so the text is written with <c>Text=</c>; element syntax is written
/// <c>&lt;sgt:LocalizeExtension Text="Cancel"/&gt;</c>. Bound values go on the element's attached <see cref="Localizations"/> properties,
/// never inside the extension: <c>{sgt:Localize Text='{Done} of {Total} files'}</c> with
/// <c>sgt:Localizations.Argument0="{x:Bind ViewModel.Done, Mode=OneWay}"</c>. Without <see cref="Text"/>, Localizations.Value is translated,
/// such as an enum. <see cref="Converter"/> maps Localizations.Value to the text to translate first, again after each language change.
/// A live text (<see cref="ILocalized"/>) as the Value, as the converter's result or as an argument is already translated: it is shown as
/// its <see cref="ILocalized.Text"/>, never looked up, and followed, so the element changes when the live text does.
/// </para>
/// <para>
/// The catalog domain is <see cref="Domain"/> when set, else the library's (library XAML uses the generated <c>{l:Localize}</c> of its own
/// root namespace), else the application's.
/// </para>
/// </remarks>
[MarkupExtensionReturnType(ReturnType = typeof(object))]
public partial class LocalizeExtension : MarkupExtension
{
    private static string? applicationDomain;

    /// <summary>
    /// Gets or sets the text (msgid); empty to translate <see cref="Localizations.ValueProperty"/>.
    /// </summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the context (msgctxt), or <see langword="null"/>.
    /// </summary>
    public string? Context { get; set; }

    /// <summary>
    /// Gets or sets the catalog domain, overriding the assembly's.
    /// </summary>
    public string? Domain { get; set; }

    /// <summary>
    /// Gets or sets the converter that maps <see cref="Localizations.ValueProperty"/> to the text to translate, such as a
    /// <see cref="LocalizableText"/> from the generated <c>Localizable(...)</c>, a string, an enum or a live text (shown as its text and
    /// followed); it translates nothing. Its language argument is the culture name of the localization manager, such as fr-CA. It is
    /// called again after each language change, and not while the element has no Value.
    /// </summary>
    public IValueConverter? Converter { get; set; }

    /// <summary>
    /// Gets or sets the parameter passed to <see cref="Converter"/>.
    /// </summary>
    public object? ConverterParameter { get; set; }

    /// <summary>
    /// Gets the catalog domain of the application, set by the generated module initializer of the app.
    /// </summary>
    internal static string? ApplicationDomain => Volatile.Read(ref applicationDomain);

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

    /// <summary>
    /// Sets the catalog domain of the application, which {sgt:Localize} and {sgt:Plural} use when they have no other; called by the module
    /// initializer the generator emits in an app.
    /// </summary>
    /// <param name="domain">The domain.</param>
    public static void SetApplicationDomain(string domain)
    {
        if (string.IsNullOrWhiteSpace(domain))
        {
            throw new ArgumentException("The domain must not be empty.", nameof(domain));
        }

        Volatile.Write(ref applicationDomain, domain);
    }

    /// <summary>
    /// Gets the domain to translate in.
    /// </summary>
    /// <param name="domain">The explicit domain, or <see langword="null"/>.</param>
    /// <param name="assemblyDomain">The library's domain, or <see langword="null"/>.</param>
    /// <returns>The domain.</returns>
    internal static string ResolveDomain(string? domain, string? assemblyDomain)
    {
        if (!string.IsNullOrEmpty(domain))
        {
            return domain!;
        }

        if (!string.IsNullOrEmpty(assemblyDomain))
        {
            return assemblyDomain!;
        }

        var application = ApplicationDomain;
        if (application != null)
        {
            return application;
        }

        var entryAssembly = Assembly.GetEntryAssembly()?.GetName().Name;
        Trace.TraceInformation($"Sundew.GetText: no application domain is set (the generator sets it in apps), so XAML uses the entry assembly's name '{entryAssembly}'.");
        return entryAssembly ?? "Application";
    }

    /// <inheritdoc/>
    protected override object ProvideValue()
    {
        return XamlProvider.OneShot(this.CreateRequest(), LocalizationManager.Current);
    }

    /// <inheritdoc/>
    protected override object ProvideValue(IXamlServiceProvider serviceProvider)
    {
        var request = this.CreateRequest();
        if (this.Converter is null && this.ConverterParameter != null)
        {
            Trace.TraceWarning($"Sundew.GetText: {request} has a ConverterParameter but no Converter, so it is ignored (SGT3021).");
        }

        return serviceProvider is null ? XamlProvider.OneShot(request, LocalizationManager.Current) : XamlProvider.Provide(request, serviceProvider, this.XamlAssemblyName);
    }

    private LocalizationRequest CreateRequest()
    {
        return new LocalizationRequest(ResolveDomain(this.Domain, this.AssemblyDomain), this.Context, this.Text, null, null, null, WinUIValueConversion.Create(this.Converter, this.ConverterParameter));
    }
}
