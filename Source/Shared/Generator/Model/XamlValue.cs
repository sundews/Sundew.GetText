// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlValue.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Model;

/// <summary>
/// A value given to a markup extension: an argument, Value or Count.
/// </summary>
/// <param name="Kind">What the value is.</param>
/// <param name="Raw">The value as written (a literal without its escapes).</param>
/// <param name="Name">The argument name: the Placeholder of an sgt:Arg, or the name derived from a binding path; <see langword="null"/> when none.</param>
/// <param name="IsExplicitName">Whether <paramref name="Name"/> is written (sgt:Arg) rather than derived.</param>
/// <param name="NameError">Why no name can be derived, or <see langword="null"/>.</param>
internal sealed record XamlValue(XamlValueKind Kind, string Raw, string? Name, bool IsExplicitName, string? NameError)
{
    /// <summary>
    /// Gets a value indicating whether the value is a binding of some kind, which a run time reads its name from.
    /// </summary>
    public bool IsBinding => this.Kind is XamlValueKind.Binding or XamlValueKind.CompiledBinding or XamlValueKind.ReflectionBinding or XamlValueKind.TemplateBinding;

    /// <summary>
    /// Gets a value indicating whether the value is an sgt:Arg that the run time names but the build cannot, because its Placeholder is a
    /// markup extension such as <c>{x:Static}</c>.
    /// </summary>
    public bool HasUnknownName { get; init; }

    /// <summary>
    /// Gets a value indicating whether the run time binds the value: a binding of any kind, or an sgt:Arg whose value is one.
    /// </summary>
    public bool IsBound { get; init; }

    /// <summary>
    /// Gets a value indicating whether the value is a <c>{DynamicResource}</c>, which WPF sets only on a dependency property.
    /// </summary>
    public bool IsDynamicResource { get; init; }
}
