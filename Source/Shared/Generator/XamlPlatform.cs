// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlPlatform.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator;

/// <summary>
/// What differs between the WPF and Avalonia generators: the dialect, the names of the generated sources and the attributes of the
/// generated extensions.
/// </summary>
internal sealed class XamlPlatform
{
    /// <summary>The WPF generator (Sundew.GetText.Wpf.Generator).</summary>
    public static readonly XamlPlatform Wpf = new XamlPlatform(
        XamlDialect.Wpf,
        "Wpf",
        "Sundew.GetText.Wpf.Generator",
        "[global::System.Windows.Markup.MarkupExtensionReturnType(typeof(object))]");

    /// <summary>The Avalonia generator (Sundew.GetText.Avalonia.Generator).</summary>
    public static readonly XamlPlatform Avalonia = new XamlPlatform(
        XamlDialect.Avalonia,
        "Avalonia",
        "Sundew.GetText.Avalonia.Generator",
        null);

    private XamlPlatform(XamlDialect dialect, string name, string toolName, string? extensionAttribute)
    {
        this.Dialect = dialect;
        this.Name = name;
        this.ToolName = toolName;
        this.ExtensionAttribute = extensionAttribute;
    }

    /// <summary>Gets the XAML dialect.</summary>
    public XamlDialect Dialect { get; }

    /// <summary>Gets the platform name, as in the package id Sundew.GetText.&lt;Name&gt;.</summary>
    public string Name { get; }

    /// <summary>Gets the generator's assembly name, for [GeneratedCode].</summary>
    public string ToolName { get; }

    /// <summary>Gets the attribute the generated extensions carry, or <see langword="null"/>.</summary>
    public string? ExtensionAttribute { get; }

    /// <summary>Gets the namespace of the generated application domain initializer.</summary>
    public string GeneratedNamespace => "Sundew.GetText." + this.Name + ".Generated";

    /// <summary>Gets the hint name of the generated extensions and application domain.</summary>
    public string ExtensionsHintName => "Sundew.GetText." + this.Name + ".Extensions.g.cs";
}
