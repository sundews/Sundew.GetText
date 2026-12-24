// --------------------------------------------------------------------------------------------------------------------
// <copyright file="XamlProvider.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Sundew.GetText.Xaml;
using WinRT;

/// <summary>
/// What {sgt:Localize} and {sgt:Plural} return from ProvideValue on WinUI: the current translation, with the target property kept live
/// through the generated property table, a Setter redirect, a binding source or a XamlReader fallback.
/// </summary>
internal static class XamlProvider
{
    private const string TextPath = "Text";

    /// <summary>
    /// Provides the value of an extension.
    /// </summary>
    /// <param name="request">What to translate.</param>
    /// <param name="serviceProvider">The service provider.</param>
    /// <param name="xamlAssemblyName">The name of the assembly whose XAML uses the extension (a library's own {l:Localize}), or
    /// <see langword="null"/> for {sgt:Localize}, which is the application's.</param>
    /// <returns>The value.</returns>
    public static object Provide(LocalizationRequest request, IXamlServiceProvider serviceProvider, string? xamlAssemblyName)
    {
        var manager = LocalizationManager.Current;
        object? target;
        object? targetPropertyObject;
        try
        {
            var provideValueTarget = serviceProvider.GetService(typeof(IProvideValueTarget)) as IProvideValueTarget;
            target = provideValueTarget?.TargetObject;
            targetPropertyObject = provideValueTarget?.TargetProperty;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // WinUI throws here when the extension is nested in another one.
            Trace.TraceInformation($"Sundew.GetText: {request} is nested in another markup extension ({exception.GetType().Name}); it is translated once.");
            return OneShot(request, manager);
        }

        // Under NativeAOT the target property arrives untyped unless it is re-wrapped from its native pointer; this call must stay.
        var targetProperty = targetPropertyObject as ProvideValueTargetProperty;
        if (targetProperty is null && targetPropertyObject is IWinRTObject winRTObject)
        {
            targetProperty = ProvideValueTargetProperty.FromAbi(winRTObject.NativeObject.ThisPtr);
        }

        if (targetProperty is null || target is null)
        {
            return OneShot(request, manager);
        }

        LocalizableProperties.CountTypedTargetProperty();
        var declaringType = GetDeclaringType(targetProperty);
        var propertyName = targetProperty.Name;
        if (propertyName == "Source" && target is not FrameworkElement && (declaringType is null || declaringType == typeof(Binding)))
        {
            var binding = As<Binding>(target);
            if (binding != null)
            {
                return ProvideBindingSource(binding, request, manager, serviceProvider, xamlAssemblyName);
            }
        }

        if (target is not FrameworkElement && propertyName == "Value")
        {
            var setter = As<Setter>(target);
            if (setter != null)
            {
                // Not identified: the arguments belong to the styled element, which can be in any file (see SetterRedirects).
                return SetterRedirects.Redirect(setter, request, manager) ?? OneShot(request, manager);
            }
        }

        if (target is not DependencyObject element)
        {
            return OneShot(request, manager);
        }

        var property = LocalizableProperties.Find(declaringType, propertyName, target);
        if (property is null)
        {
            var fallback = ProvideFallback(element, declaringType, propertyName, request, manager, serviceProvider, xamlAssemblyName, out property);
            if (fallback != null)
            {
                return fallback;
            }

            if (property is null)
            {
                return OneShot(request, manager);
            }
        }

        var xamlFile = Identify(request, serviceProvider, target, xamlAssemblyName);
        var localizationTarget = new LocalizationTarget(element, property, request, manager, xamlFile, null);
        localizationTarget.Attach(element);
        return localizationTarget.ComputeFirst(element);
    }

    /// <summary>
    /// Translates once, as a string.
    /// </summary>
    /// <param name="request">What to translate.</param>
    /// <param name="manager">The manager.</param>
    /// <returns>The translation.</returns>
    public static string OneShot(LocalizationRequest request, LocalizationManager manager)
    {
        return request.Translate(manager, ArgumentInput.Empty, null);
    }

    private static string? Identify(LocalizationRequest request, IXamlServiceProvider serviceProvider, object target, string? xamlAssemblyName)
    {
        return ArgumentNames.Table.Knows(request.Context, request.Text, request.PluralText) ? ArgumentNames.Identify(serviceProvider, target, xamlAssemblyName) : null;
    }

    private static object ProvideBindingSource(Binding binding, LocalizationRequest request, LocalizationManager manager, IXamlServiceProvider serviceProvider, string? xamlAssemblyName)
    {
        try
        {
            if (string.IsNullOrEmpty(binding.Path?.Path))
            {
                binding.Path = new PropertyPath(TextPath);
            }
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Trace.TraceWarning($"Sundew.GetText: filling the empty Path of the binding of {request} threw {exception.GetType().Name}; write Path=Text.");
        }

        if (request.Conversion != null)
        {
            Trace.TraceWarning($"Sundew.GetText: {request} is the Source of a Binding, which gets no Value of its element, so its Converter is never called (SGT3020).");
        }

        var file = Identify(request, serviceProvider, binding, xamlAssemblyName);
        return new BindableLocalizedText(request, manager, null, file);
    }

    private static object? ProvideFallback(DependencyObject element, Type? declaringType, string propertyName, LocalizationRequest request, LocalizationManager manager, IXamlServiceProvider serviceProvider, string? xamlAssemblyName, out TargetProperty? property)
    {
        property = null;
        var file = Identify(request, serviceProvider, element, xamlAssemblyName);
        if (IsFrameworkType(declaringType))
        {
            // A framework dependency property the generator did not see (XamlReader.Load): bind it to a live text the element holds, so its
            // values (set after this call, or changed later) refresh it.
            return Bind(BindableLocalizedText.ForElement(request, manager, element, file));
        }

        IXamlMember? member = null;
        try
        {
            member = (Application.Current as IXamlMetadataProvider)?.GetXamlType(element.GetType())?.GetMember(propertyName);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Trace.TraceInformation($"Sundew.GetText: the XAML metadata of {element.GetType().FullName}.{propertyName} threw {exception.GetType().Name}.");
        }

        if (member != null && !member.IsReadOnly)
        {
            if (member.IsDependencyProperty)
            {
                return Bind(BindableLocalizedText.ForElement(request, manager, element, file));
            }

            var xamlMember = member;
            property = new TargetProperty((target, value) => xamlMember.SetValue(target, value), propertyName);
            return null;
        }

        Trace.TraceWarning(
            $"Sundew.GetText: {request} sets {declaringType?.FullName ?? element.GetType().FullName}.{propertyName}, which no compiled XAML uses, so it is translated once; "
            + $"add [assembly: Sundew.GetText.LocalizableProperty(typeof({declaringType?.FullName ?? element.GetType().FullName}), \"{propertyName}\")].");
        return null;
    }

    private static Binding Bind(BindableLocalizedText source)
    {
        return new Binding { Source = source, Path = new PropertyPath(TextPath), Mode = BindingMode.OneWay };
    }

    private static bool IsFrameworkType(Type? type)
    {
        var name = type?.Namespace;
        return name != null && (name == "Microsoft.UI.Xaml" || name.StartsWith("Microsoft.UI.Xaml.", StringComparison.Ordinal));
    }

    private static Type? GetDeclaringType(ProvideValueTargetProperty targetProperty)
    {
        try
        {
            var declaringType = targetProperty.DeclaringType;

            // Under NativeAOT CsWinRT hands out a placeholder type for types it cannot map (seen for Binding.Source), whose members throw.
            if (declaringType != null)
            {
                _ = declaringType.FullName;
                _ = declaringType.Name;
                _ = declaringType.BaseType;
            }

            return declaringType;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return null;
        }
    }

    private static T? As<T>(object target)
        where T : class
    {
        if (target is T typed)
        {
            return typed;
        }

        if (target is DependencyObject and IWinRTObject)
        {
            try
            {
                // Under CsWinRT a framework object can arrive as an RCW of a base class; the cast queries its native interface.
                return target.As<T>();
            }
            catch (InvalidCastException)
            {
                return null;
            }
        }

        return null;
    }
}
