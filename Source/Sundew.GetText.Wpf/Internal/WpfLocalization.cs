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
/// The <c>ProvideValue</c> of {sgt:Localize} and {sgt:Plural} on WPF: resolves the domain, collects the arguments and
/// returns what the target takes: a binding, the live text for a Binding's Source, or the text translated once.
/// </summary>
internal static class WpfLocalization
{
    private const string SharedDpTypeName = "System.Windows.SharedDp";

    // The domain of an extension in template content, resolved when WPF reads the template: only then does the XAML writer name the
    // assembly of a Generic.xaml, which has no URI. The instances of the template are provided later, when that writer is closed.
    private static readonly ConditionalWeakTable<object, string> TemplateDomains = new ConditionalWeakTable<object, string>();

    // The paths this package filled in, by binding: a nested usage, or a Source without a path.
    private static readonly ConditionalWeakTable<Binding, PropertyPath> FilledPaths = new ConditionalWeakTable<Binding, PropertyPath>();

    // The binding of a translation written as a positional argument, by the text provided for it. A positional argument is a constructor
    // argument, for which WPF gives no target, so the extension cannot know whether the constructor takes a binding: it provides a text,
    // and an outer extension of this package looks up the binding by that very string instance.
    private static readonly ConditionalWeakTable<string, BindingBase> PositionalBindings = new ConditionalWeakTable<string, BindingBase>();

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

        usage.TraceUnusedConversion();
        var manager = LocalizationManager.Current;
        var domain = ResolveDomain(usage, serviceProvider);
        if (string.IsNullOrEmpty(usage.Text) && (usage.IsPlural || usage.Value is null))
        {
            Trace.TraceWarning($"Sundew.GetText: {usage} has no text{(usage.IsPlural ? string.Empty : " and no Value")}, so it shows an empty string.");
            return CreateConstant(string.Empty, target);
        }

        var builder = new WpfArgumentPlanBuilder(usage);
        if (!builder.TryBuild(out var plan))
        {
            return CreateConstant(usage.Text, target);
        }

        var request = new LocalizationRequest(domain, usage.Context, usage.Text ?? string.Empty, usage.IsPlural ? usage.PluralText ?? string.Empty : null, plan.CountName, usage.NullText, usage.Conversion);

        // A usage that may show a live text also gets its element and the element's live text signal, after the other children, so the
        // converter can follow the live text on that element.
        var followIndex = plan.MayShowLiveText(request) ? 1 + plan.Children.Count : -1;
        var converter = new LocalizationConverter(request, manager, plan.Entry, plan.Layout, builder.Nested, builder.HasBoundValues, followIndex);
        if (targetObject is null)
        {
            // Code or XamlReader without a target: the current translation, once; a positional argument of an outer extension is live.
            var text = converter.TranslateOnce();
            return target is null ? text : CreatePositional(text, CreateBinding(plan, request, manager, converter));
        }

        if (targetObject is Binding sourceBinding && target!.TargetProperty is PropertyInfo { Name: nameof(Binding.Source) })
        {
            return CreateSource(usage, sourceBinding, request, plan, manager, converter);
        }

        if (targetObject is TriggerBase or Condition)
        {
            Trace.TraceInformation($"Sundew.GetText: {usage} is a trigger or condition value, which cannot be bound; it is translated once.");
            return converter.TranslateOnce();
        }

        var binding = CreateBinding(plan, request, manager, converter);
        if (targetObject is DependencyObject && target!.TargetProperty is DependencyProperty)
        {
            return binding.ProvideValue(serviceProvider!);
        }

        if (targetObject is SetterBase || IsBindingSlot(targetObject, target!.TargetProperty))
        {
            // A setter applies the binding to each element; an argument of another extension or a MultiBinding takes it as a child.
            if (binding is MultiBinding && GetBindingWithChildren(targetObject) is { } parent)
            {
                throw new NotSupportedException($"{usage} has arguments, a Value or a count, so it cannot be a child of a {parent}, where WPF takes only a Binding. Write the whole text as one {{sgt:Localize}} with it as an argument, as in {{sgt:Localize 'In {{0}}', Argument0={{sgt:{(usage.IsPlural ? "Plural" : "Localize")} ...}}}}.");
            }

            return binding;
        }

        Trace.TraceInformation($"Sundew.GetText: {usage} is set on a property of {targetObject.GetType().FullName} that cannot be bound, so it is translated once.");
        return converter.TranslateOnce();
    }

    /// <summary>
    /// Resolves the catalog domain of a usage.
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
    /// Determines whether the path of a binding was filled in by this package, for a nested usage or a Source without a path, so it gives no
    /// argument name. A path written in XAML gives its name, also to a live text and when it is set after the Source.
    /// </summary>
    /// <param name="binding">The binding.</param>
    /// <returns><see langword="true"/> when the path was filled in.</returns>
    public static bool HasFilledPath(Binding binding)
    {
        return FilledPaths.TryGetValue(binding, out var path) && ReferenceEquals(binding.Path, path);
    }

    /// <summary>
    /// Gets the binding of a translation that was written as a positional argument, from the text provided for it.
    /// </summary>
    /// <param name="value">The value of the constructor argument.</param>
    /// <returns>The binding, or <see langword="null"/> when the value is not such a text.</returns>
    public static BindingBase? GetPositionalBinding(object? value)
    {
        return value is string text && PositionalBindings.TryGetValue(text, out var binding) ? binding : null;
    }

    /// <summary>
    /// Creates the binding that a {TemplateBinding} stands for, because a MultiBinding takes only a Binding.
    /// </summary>
    /// <param name="templateBinding">The {TemplateBinding}.</param>
    /// <returns>The binding to the templated parent.</returns>
    public static Binding CreateTemplatedParentBinding(TemplateBindingExtension templateBinding)
    {
        return new Binding
        {
            RelativeSource = RelativeSource.TemplatedParent,
            Path = new PropertyPath(templateBinding.Property),
            Converter = templateBinding.Converter,
            ConverterParameter = templateBinding.ConverterParameter,
            Mode = BindingMode.OneWay,
        };
    }

    /// <summary>
    /// Throws for a MultiBinding or PriorityBinding written as an argument, which WPF does not take as a child of the translation's MultiBinding.
    /// </summary>
    /// <param name="binding">The binding.</param>
    /// <param name="owner">The extension it is an argument of, as it is named in the exception.</param>
    /// <exception cref="NotSupportedException">The binding is not a Binding.</exception>
    public static void ThrowIfItCannotBeAChild(BindingBase binding, string owner)
    {
        if (binding is not Binding)
        {
            throw new NotSupportedException($"{owner} has a {binding.GetType().Name} as an argument, where WPF takes only a Binding. Write each of its bindings as an argument of its own, or bind to one property that has the value.");
        }
    }

    private static object? CreateConstant(string? text, IProvideValueTarget? target)
    {
        // An argument of another extension takes only a binding.
        return target?.TargetObject is { } targetObject && IsBindingSlot(targetObject, target.TargetProperty) ? new ConstantBinding(text ?? string.Empty) : text;
    }

    private static string CreatePositional(string text, BindingBase binding)
    {
        // A string instance of its own, so no other text finds the binding. There is only one empty string, so a translation without a
        // text yet, such as a plural whose count is not bound yet, is a space; only an extension of another package sees it.
        var positional = text.Length == 0 ? new string(' ', 1) : new string(text.AsSpan());
        PositionalBindings.Add(positional, binding);
        return positional;
    }

    private static string? GetBindingWithChildren(object targetObject)
    {
        // WPF gives the MultiBinding or its collection of children as the target.
        return targetObject switch
        {
            MultiBinding => nameof(MultiBinding),
            PriorityBinding => nameof(PriorityBinding),
            Collection<BindingBase> when targetObject.GetType().Assembly == typeof(MultiBinding).Assembly => "MultiBinding or PriorityBinding",
            _ => null,
        };
    }

    private static void FillPath(Binding binding)
    {
        var path = new PropertyPath(nameof(ILocalized.Text));
        binding.Path = path;
        FilledPaths.AddOrUpdate(binding, path);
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
        if (targetObject is LocalizeExtension or PluralExtension or ArgExtension or Collection<BindingBase>)
        {
            return true;
        }

        // Not the StringFormat, FallbackValue and other plain values of a MultiBinding or PriorityBinding: their children are in a collection.
        return targetProperty is PropertyInfo property && property.PropertyType != typeof(object) && property.PropertyType.IsAssignableFrom(typeof(MultiBinding));
    }

    private static object CreateSource(ExtensionUsage usage, Binding binding, LocalizationRequest request, XamlArgumentPlan<BindingBase> plan, LocalizationManager manager, LocalizationConverter converter)
    {
        // The path is filled when it is left out, and the binding is one way, because a translation cannot be written back.
        if (binding.Path is null || string.IsNullOrEmpty(binding.Path.Path))
        {
            FillPath(binding);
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

        if (converter.HasBoundValues)
        {
            Trace.TraceWarning($"Sundew.GetText: {usage} is the Source of a Binding, which cannot take bound values; it shows the text without them (SGT3016).");
        }

        if (plan.IsPlain(request))
        {
            return request.Context is null ? manager.Text(request.Domain, request.Text) : manager.Particular(request.Domain, request.Context, request.Text);
        }

        return converter.CreateConstantTranslation(new DispatcherUiThread(Dispatcher.CurrentDispatcher));
    }

    private static BindingBase CreateBinding(XamlArgumentPlan<BindingBase> plan, LocalizationRequest request, LocalizationManager manager, LocalizationConverter converter)
    {
        // A plain text binds to the live text; anything else is a MultiBinding of the language signal and the bound values.
        if (plan.IsPlain(request))
        {
            var text = request.Context is null ? manager.Text(request.Domain, request.Text) : manager.Particular(request.Domain, request.Context, request.Text);
            var binding = new Binding { Source = text, Mode = BindingMode.OneWay };
            FillPath(binding);
            return binding;
        }

        var multiBinding = new MultiBinding { Mode = BindingMode.OneWay, Converter = converter };
        multiBinding.Bindings.Add(LocalizationSignal.Get(manager).CreateBinding());
        foreach (var child in plan.Children)
        {
            multiBinding.Bindings.Add(child);
        }

        if (plan.MayShowLiveText(request))
        {
            var (element, version) = LiveTextSignal.CreateChildren();
            multiBinding.Bindings.Add(element);
            multiBinding.Bindings.Add(version);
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
