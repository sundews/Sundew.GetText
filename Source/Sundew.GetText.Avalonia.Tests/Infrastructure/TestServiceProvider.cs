// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestServiceProvider.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Avalonia.Tests.Infrastructure;

using System;
using global::Avalonia.Markup.Xaml;

/// <summary>
/// The services Avalonia's compiled XAML gives a markup extension, for calling ProvideValue from a test.
/// </summary>
public sealed class TestServiceProvider : IServiceProvider, IProvideValueTarget, IUriContext, IRootObjectProvider
{
    public TestServiceProvider(object? targetObject, object? targetProperty, Uri? baseUri = null, object? root = null)
    {
        this.TargetObject = targetObject!;
        this.TargetProperty = targetProperty!;
        this.BaseUri = baseUri!;
        this.RootObject = root!;
    }

    public object TargetObject { get; }

    public object TargetProperty { get; }

    public Uri BaseUri { get; set; }

    public object RootObject { get; }

    public object IntermediateRootObject => this.RootObject;

    public object? GetService(Type serviceType)
    {
        if (serviceType == typeof(IProvideValueTarget))
        {
            return this.TargetObject is null ? null : this;
        }

        if (serviceType == typeof(IUriContext))
        {
            return this.BaseUri is null ? null : this;
        }

        if (serviceType == typeof(IRootObjectProvider))
        {
            return this.RootObject is null ? null : this;
        }

        return null;
    }
}
