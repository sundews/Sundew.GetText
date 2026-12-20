// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WpfLocalization.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Xaml;

/// <summary>
/// The <c>ProvideValue</c> of {sgt:Localize} and {sgt:Plural} on WPF: resolves the domain (decision 25), collects the arguments and
/// returns what the target takes: a binding, the live text for a Binding's Source (decision 20), or the text translated once.
/// </summary>
internal static class WpfLocalization
{
    private const string SharedDpTypeName = "System.Windows.SharedDp";

    // The domain of an extension in template content, resolved when WPF reads the template: only then does the XAML writer name the
    // assembly of a Generic.xaml, which has no URI. The instances of the template are provided later, when that writer is closed.
    private static readonly ConditionalWeakTable<object, string> TemplateDomains = new ConditionalWeakTable<object, string>();

    /// <summary>
    /// Provides the value of a usage.
    /// </summary>
    /// <param name="usage">The usage.</param>
    /// <param name="serviceProvider">The service provider.</param>
    /// <returns>The value.</returns>
    public static object? Provide(ExtensionUsage usage, IServiceProvider? serviceProvider)
    {
        var target = serviceProvider?.GetService(typeof(IProvideValueTarget)) as IProvideValueTarget;
        var targetObject = target?.TargetObject;
        if (targetObject != null && targetObject.GetType().FullName == SharedDpTypeName)
        {
            // Template content: WPF calls ProvideValue again for every instance of the template.
            RememberTemplateDomain(usage, serviceProvider);
            return usage.Extension;
        }

        var manager = LocalizationManager.Default;
        var domain = ResolveDomain(usage, serviceProvider);
        if (string.IsNullOrEmpty(usage.Text) && (usage.IsPlural || usage.Value is null))
        {
            Trace.TraceWarning($"Sundew.GetText: {usage} has no text{(usage.IsPlural ? string.Empty : " and no Value")}, so it shows an empty string.");
            return string.Empty;
        }

        if (!new WpfArgumentPlanBuilder(usage).TryBuild(out var plan))
        {
            return usage.Text;
        }

        var request = new LocalizationRequest(domain, usage.Context, usage.Text ?? string.Empty, usage.IsPlural ? usage.PluralText ?? string.Empty : null, plan.CountName, usage.NullText);
        if (targetObject is null)
        {
            // Code or XamlReader without a target: the current translation, once.
            return plan.TranslateOnce(request, manager);
        }

        if (targetObject is Binding sourceBinding && target!.TargetProperty is PropertyInfo { Name: nameof(Binding.Source) })
        {
            return CreateSource(usage, sourceBinding, request, plan, manager);
        }

        if (targetObject is TriggerBase or Condition)
        {
            Trace.TraceInformation($"Sundew.GetText: {usage} is a trigger or condition value, which cannot be bound; it is translated once.");
            return plan.TranslateOnce(request, manager);
        }

        var binding = CreateBinding(plan, request, manager);
        if (targetObject is DependencyObject && target!.TargetProperty is DependencyProperty)
        {
            return binding.ProvideValue(serviceProvider!);
        }

        if (targetObject is SetterBase || IsBindingSlot(targetObject, target!.TargetProperty))
        {
            // A setter applies the binding to each element; an argument of another extension or a MultiBinding takes it as a child.
            return binding;
        }

        Trace.TraceInformation($"Sundew.GetText: {usage} is set on a property of {targetObject.GetType().FullName} that cannot be bound, so it is translated once.");
        return plan.TranslateOnce(request, manager);
    }

    /// <summary>
    /// Resolves the catalog domain of a usage (decision 25).
    /// </summary>
    /// <param name="usage">The usage.</param>
    /// <param name="serviceProvider">The service provider.</param>
    /// <returns>The domain.</returns>
    public static string ResolveDomain(ExtensionUsage usage, IServiceProvider? serviceProvider)
    {
        if (!string.IsNullOrEmpty(usage.Domain) || !string.IsNullOrEmpty(usage.AssemblyDomain))
        {
            return XamlDomain.Resolve(usage.Domain, usage.AssemblyDomain, null, null);
        }

        var uriAssembly = XamlDomain.GetAssemblyName((serviceProvider?.GetService(typeof(IUriContext)) as IUriContext)?.BaseUri);
        var writerAssembly = uriAssembly is null ? GetWriterAssembly(serviceProvider) : null;
        if (uriAssembly is null && writerAssembly is null && TemplateDomains.TryGetValue(usage.Extension, out var templateDomain))
        {
            return templateDomain;
        }

        return XamlDomain.Resolve(null, null, uriAssembly, writerAssembly);
    }

    /// <summary>
    /// Determines whether a binding is one this package created for a nested usage, which gives no argument name.
    /// </summary>
    /// <param name="binding">The binding.</param>
    /// <returns><see langword="true"/> for a nested usage.</returns>
    public static bool IsLocalizationBinding(BindingBase binding)
    {
        return binding switch
        {
            Binding { Source: ILocalized } => true,
            MultiBinding { Converter: LocalizationConverter } => true,
            _ => false,
        };
    }

    private static void RememberTemplateDomain(ExtensionUsage usage, IServiceProvider? serviceProvider)
    {
        if (!string.IsNullOrEmpty(usage.Domain) || !string.IsNullOrEmpty(usage.AssemblyDomain))
        {
            return;
        }

        var uriAssembly = XamlDomain.GetAssemblyName((serviceProvider?.GetService(typeof(IUriContext)) as IUriContext)?.BaseUri);
        var assembly = uriAssembly ?? GetWriterAssembly(serviceProvider);
        if (assembly != null)
        {
            TemplateDomains.AddOrUpdate(usage.Extension, XamlDomain.FromAssembly(assembly));
        }
    }

    private static bool IsBindingSlot(object targetObject, object? targetProperty)
    {
        if (targetObject is LocalizeExtension or PluralExtension or ArgExtension or Collection<BindingBase> or MultiBinding or PriorityBinding)
        {
            return true;
        }

        return targetProperty is PropertyInfo property && property.PropertyType != typeof(object) && property.PropertyType.IsAssignableFrom(typeof(MultiBinding));
    }

    private static object CreateSource(ExtensionUsage usage, Binding binding, LocalizationRequest request, XamlArgumentPlan<BindingBase> plan, LocalizationManager manager)
    {
        // Decision 20: the path is filled when it is left out, and the binding is one way, because a translation cannot be written back.
        if (binding.Path is null || string.IsNullOrEmpty(binding.Path.Path))
        {
            binding.Path = new PropertyPath(nameof(ILocalized.Value));
        }

        if (binding.Mode is BindingMode.TwoWay or BindingMode.OneWayToSource)
        {
            Trace.TraceWarning($"Sundew.GetText: {usage} is the Source of a Binding with Mode={binding.Mode}, but a translation cannot be written back, so it is bound OneWay.");
            binding.Mode = BindingMode.OneWay;
        }
        else if (binding.Mode == BindingMode.Default)
        {
            binding.Mode = BindingMode.OneWay;
        }

        if (plan.HasBindings)
        {
            Trace.TraceWarning($"Sundew.GetText: {usage} is the Source of a Binding, which cannot take bound values; it shows the text without them (SGT3016).");
        }

        if (plan.IsPlain(request))
        {
            return request.Context is null ? manager.Text(request.Domain, request.Text) : manager.Particular(request.Domain, request.Context, request.Text);
        }

        return new ConstantTranslation(request, manager, plan.CreateConstantInput(), plan.Entry, new DispatcherUiThread(Dispatcher.CurrentDispatcher));
    }

    private static BindingBase CreateBinding(XamlArgumentPlan<BindingBase> plan, LocalizationRequest request, LocalizationManager manager)
    {
        // A plain text binds to the live text; anything else is a MultiBinding of the language signal and the bound values.
        if (plan.IsPlain(request))
        {
            var text = request.Context is null ? manager.Text(request.Domain, request.Text) : manager.Particular(request.Domain, request.Context, request.Text);
            return new Binding(nameof(LocalizedText.Value)) { Source = text, Mode = BindingMode.OneWay };
        }

        var multiBinding = new MultiBinding { Mode = BindingMode.OneWay, Converter = new LocalizationConverter(request, manager, plan.Entry, plan.Layout) };
        multiBinding.Bindings.Add(LocalizationSignal.Get(manager).CreateBinding());
        foreach (var child in plan.Children)
        {
            multiBinding.Bindings.Add(child);
        }

        return multiBinding;
    }

    private static string? GetWriterAssembly(IServiceProvider? serviceProvider)
    {
        try
        {
            var factory = serviceProvider?.GetService(typeof(IXamlObjectWriterFactory)) as IXamlObjectWriterFactory;
            return factory?.GetParentSettings()?.AccessLevel?.AssemblyAccessToAssemblyName?.Name;
        }
        catch (InvalidOperationException)
        {
            // GetParentSettings throws once the writer is closed (a deferred template); the domain then falls back further.
            return null;
        }
    }
}
