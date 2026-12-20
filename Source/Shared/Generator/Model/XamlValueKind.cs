// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlValueKind.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Model;

/// <summary>
/// What a value given to a markup extension is.
/// </summary>
internal enum XamlValueKind
{
    /// <summary>A literal text.</summary>
    Literal,

    /// <summary>A <c>{Binding}</c> (on Avalonia a compiled binding unless the file says otherwise).</summary>
    Binding,

    /// <summary>An Avalonia <c>{CompiledBinding}</c>.</summary>
    CompiledBinding,

    /// <summary>An Avalonia <c>{ReflectionBinding}</c>.</summary>
    ReflectionBinding,

    /// <summary>A <c>{TemplateBinding}</c>.</summary>
    TemplateBinding,

    /// <summary>A WPF <c>MultiBinding</c>.</summary>
    MultiBinding,

    /// <summary>A WPF <c>PriorityBinding</c>.</summary>
    PriorityBinding,

    /// <summary>An <c>{x:Static}</c>.</summary>
    Static,

    /// <summary>An <c>{sgt:Arg}</c> or <c>&lt;sgt:Arg&gt;</c>.</summary>
    Arg,

    /// <summary>Any other markup extension or object element.</summary>
    OtherExtension,
}
