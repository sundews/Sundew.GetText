// --------------------------------------------------------------------------------------------------------------------
// <copyright file="AvaloniaLocalization.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Data;
using Avalonia.Data.Core;
using Avalonia.Markup.Xaml;
using Avalonia.Markup.Xaml.MarkupExtensions.CompiledBindings;
using Avalonia.Markup.Xaml.XamlIl.Runtime;
using Avalonia.Styling;

/// <summary>
/// The <c>ProvideValue</c> of {sgt:Localize} and {sgt:Plural} on Avalonia: resolves the domain, collects the arguments and
/// returns what the target takes: a binding (with Template priority in a template), the live text for a Binding's
/// Source, or the text translated once.
/// </summary>
/// <remarks>
/// Every value returned is NativeAOT safe: a string, the live text's <c>ToBinding()</c>, a compiled binding with a hand-built path, or a
/// MultiBinding of such bindings. A raw <see cref="IObservable{T}"/> is never returned: Avalonia 12 throws on it at load.
/// </remarks>
internal static class AvaloniaLocalization
{
    private const string SourcePropertyName = "Source";

    private static readonly IPropertyInfo TextInfo = new ClrPropertyInfo(nameof(ILocalized.Text), static x => ((ILocalized)x).Text, null, typeof(string));

    // A compiled binding path is immutable, so every binding to a live text shares one, which also tells it from a path written in XAML.
    private static readonly CompiledBindingPath TextPath = new CompiledBindingPathBuilder().Property(TextInfo, PropertyInfoAccessorFactory.CreateInpcPropertyAccessor).Build();

    // A string of its own, so that the path of a reflection binding filled by the extension can be told from a Text written in XAML.
    private static readonly string ReflectionTextPath = new string(nameof(ILocalized.Text).ToCharArray());

    // Inside a control template the live text is bound by a compiled binding, which holds its source weakly, so the target
    // keeps the text alive. A binding's Source is held weakly too, so the XAML root keeps it alive.
    private static readonly ConditionalWeakTable<object, List<object>> KeepAlive = new ConditionalWeakTable<object, List<object>>();

    // The translation behind a binding that was provided for an argument of another translation.
    private static readonly ConditionalWeakTable<BindingBase, NestedTranslation> NestedTranslations = new ConditionalWeakTable<BindingBase, NestedTranslation>();

    /// <summary>
    /// Gets or sets a callback that receives each object that keeps a target live: the live text of a binding, the converter of a
    /// MultiBinding, or the set of live texts an element follows. Only the Avalonia tester sets it, to check that removed controls and their translations are collected.
    /// </summary>
    internal static Action<object>? LiveObjectCreated { get; set; }

    /// <summary>
    /// Provides the value of a usage.
    /// </summary>
    /// <param name="usage">The usage.</param>
    /// <param name="serviceProvider">The service provider.</param>
    /// <returns>The value.</returns>
    public static object Provide(ExtensionUsage usage, IServiceProvider? serviceProvider)
    {
        var target = serviceProvider?.GetService(typeof(IProvideValueTarget)) as IProvideValueTarget;
        var targetObject = target?.TargetObject;
        var targetProperty = target?.TargetProperty;
        usage.TraceUnusedConversion();
        var manager = LocalizationManager.Current;
        var domain = ResolveDomain(usage, serviceProvider);
        if (string.IsNullOrEmpty(usage.Text) && (usage.IsPlural || usage.Value is null))
        {
            Trace.TraceWarning($"Sundew.GetText: {usage} has no text{(usage.IsPlural ? string.Empty : " and no Value")}, so it shows an empty string.");
            return string.Empty;
        }

        if (!new AvaloniaArgumentPlanBuilder(usage).TryBuild(out var plan))
        {
            return usage.Text ?? string.Empty;
        }

        var request = new LocalizationRequest(domain, usage.Context, usage.Text ?? string.Empty, usage.IsPlural ? usage.PluralText ?? string.Empty : null, plan.CountName, usage.NullText, usage.Conversion);
        if (targetObject is null)
        {
            // Code: the current translation, once. (Avalonia gives a positional argument of another extension the outer target, so that
            // one arrives below with the element and its property and is live.)
            return TranslateOnce(plan, request, manager);
        }

        if (targetObject is CompiledBinding or ReflectionBinding && IsSourceProperty(targetProperty))
        {
            return CreateSource(usage, (BindingBase)targetObject, request, plan, manager, serviceProvider!);
        }

        if (targetObject is AvaloniaObject avaloniaObject && targetProperty is AvaloniaProperty)
        {
            var isTemplate = serviceProvider!.GetService(typeof(IAvaloniaXamlIlControlTemplateProvider)) != null;
            if (!plan.IsPlain(request))
            {
                return Track(CreateMultiBinding(plan, request, manager, isTemplate ? BindingPriority.Template : BindingPriority.LocalValue));
            }

            var text = Track(CreateText(request, manager));
            return isTemplate ? CreateTemplateBinding(avaloniaObject, text) : text.ToBinding();
        }

        if (targetObject is SetterBase || IsBindingSlot(targetObject, targetProperty))
        {
            // A setter applies the binding to each styled control at the style's priority; an argument of another extension takes it as a child.
            BindingBase binding;
            NestedTranslation nested;
            if (plan.IsPlain(request))
            {
                var text = Track(CreateText(request, manager));
                binding = text.ToBinding();
                nested = new NestedTranslation(false, () => text);
            }
            else
            {
                binding = Track(CreateMultiBinding(plan, request, manager, BindingPriority.LocalValue));
                nested = new NestedTranslation(HasBoundValues(plan), () => CreateConstantTranslation(plan, request, manager));
            }

            NestedTranslations.Add(binding, nested);
            return binding;
        }

        Trace.TraceInformation($"Sundew.GetText: {usage} is set on a property of {targetObject.GetType().FullName} that cannot be bound, so it is translated once.");
        return TranslateOnce(plan, request, manager);
    }

    /// <summary>
    /// Resolves the catalog domain of a usage: Domain=, the library's generated extension, the XAML file's <c>avares://</c>
    /// URI, the application's domain.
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
        return XamlDomain.Resolve(null, null, uriAssembly, null);
    }

    /// <summary>
    /// Determines whether the path of a binding was filled in by this package, for a nested usage or a Source without a path, so it gives no
    /// argument name. A path written in XAML gives its name, also to a live text.
    /// </summary>
    /// <param name="binding">The binding.</param>
    /// <returns><see langword="true"/> when the path was filled in.</returns>
    public static bool HasFilledPath(BindingBase binding)
    {
        return binding switch
        {
            CompiledBinding compiledBinding => ReferenceEquals(compiledBinding.Path, TextPath),
            ReflectionBinding reflectionBinding => ReferenceEquals(reflectionBinding.Path, ReflectionTextPath),
            _ => false,
        };
    }

    private static ILocalized CreateText(LocalizationRequest request, LocalizationManager manager)
    {
        return request.Context is null ? manager.Text(request.Domain, request.Text) : manager.Particular(request.Domain, request.Context, request.Text);
    }

    private static bool HasBoundValues(XamlArgumentPlan<BindingBase> plan)
    {
        return plan.Children.Any(static x => !NestedTranslations.TryGetValue(x, out var nested) || nested.HasBoundValues);
    }

    private static string TranslateOnce(XamlArgumentPlan<BindingBase> plan, LocalizationRequest request, LocalizationManager manager)
    {
        return request.Translate(manager, CreateConstantInput(plan), plan.Entry);
    }

    private static ConstantTranslation CreateConstantTranslation(XamlArgumentPlan<BindingBase> plan, LocalizationRequest request, LocalizationManager manager)
    {
        // The nested translations are created first, so they are told of a language change before the outer one reads their texts.
        return new ConstantTranslation(request, manager, CreateConstantInput(plan), plan.Entry, AvaloniaUiThread.Instance);
    }

    private static ArgumentInput CreateConstantInput(XamlArgumentPlan<BindingBase> plan)
    {
        // The constants, and the nested translations as live texts; the bound values count as not set.
        return plan.Layout.CreateInput(index => GetNested(plan, index)?.CreateLiveText(), index => GetNested(plan, index) != null);
    }

    private static NestedTranslation? GetNested(XamlArgumentPlan<BindingBase> plan, int index)
    {
        // Child 0 is the language signal, which is not in the plan.
        return NestedTranslations.TryGetValue(plan.Children[index - 1], out var nested) ? nested : null;
    }

    private static CompiledBinding CreateTemplateBinding(AvaloniaObject target, ILocalized text)
    {
        // A ToBinding result would get LocalValue priority and override the style triggers and theme setters of the control.
        Keep(target, text);
        return new CompiledBinding(TextPath) { Source = text, Mode = BindingMode.OneWay, Priority = BindingPriority.Template };
    }

    private static MultiBinding CreateMultiBinding(XamlArgumentPlan<BindingBase> plan, LocalizationRequest request, LocalizationManager manager, BindingPriority priority)
    {
        // The MultiBinding of the language signal and the bound values translates and formats on every change of either. A usage that may
        // show a live text also gets its element and the element's live text signal, after the other children, so the converter can follow
        // the live text on that element.
        var followIndex = plan.MayShowLiveText(request) ? 1 + plan.Children.Count : -1;
        var multiBinding = new MultiBinding
        {
            Mode = BindingMode.OneWay,
            Priority = priority,
            Converter = new LocalizationConverter(request, manager, plan.Entry, plan.Layout, followIndex),
        };
        multiBinding.Bindings.Add(LocalizationSignal.Get(manager).CreateBinding());
        foreach (var child in plan.Children)
        {
            multiBinding.Bindings.Add(child);
        }

        if (followIndex >= 0)
        {
            var (element, version) = LiveTextSignal.CreateChildren();
            multiBinding.Bindings.Add(element);
            multiBinding.Bindings.Add(version);
        }

        return multiBinding;
    }

    private static bool IsSourceProperty(object? targetProperty)
    {
        return targetProperty is not IPropertyInfo property || property.Name == SourcePropertyName;
    }

    private static bool IsBindingSlot(object targetObject, object? targetProperty)
    {
        // A MultiBinding takes bindings as its children only, not as its StringFormat, FallbackValue and other plain values.
        return targetObject is LocalizeExtension or PluralExtension or ArgExtension or List<object?>
            || (targetObject is MultiBinding && targetProperty is not IPropertyInfo { Name: not nameof(MultiBinding.Bindings) });
    }

    private static object CreateSource(ExtensionUsage usage, BindingBase binding, LocalizationRequest request, XamlArgumentPlan<BindingBase> plan, LocalizationManager manager, IServiceProvider serviceProvider)
    {
        if (HasBoundValues(plan))
        {
            Trace.TraceWarning($"Sundew.GetText: {usage} is the Source of a Binding, which cannot take bound values; it shows the text without them (SGT3016).");
        }

        ILocalized live = plan.IsPlain(request)
            ? CreateText(request, manager)
            : CreateConstantTranslation(plan, request, manager);

        // The path is filled when it is left out, and the binding is one way, because a translation cannot be written back.
        switch (binding)
        {
            case CompiledBinding compiledBinding:
                if (compiledBinding.Path is null || compiledBinding.Path.ToString().Length == 0)
                {
                    compiledBinding.Path = TextPath;
                }

                compiledBinding.Mode = GetSourceMode(usage, compiledBinding.Mode);
                break;
            case ReflectionBinding reflectionBinding:
                if (string.IsNullOrEmpty(reflectionBinding.Path))
                {
                    reflectionBinding.Path = ReflectionTextPath;
                }

                reflectionBinding.Mode = GetSourceMode(usage, reflectionBinding.Mode);
                break;
        }

        Track(live);

        // An Avalonia binding holds its source weakly, so the root of the XAML keeps the translation alive.
        var roots = serviceProvider.GetService(typeof(IRootObjectProvider)) as IRootObjectProvider;
        var root = roots?.IntermediateRootObject ?? roots?.RootObject;
        if (root != null)
        {
            Keep(root, live);
        }
        else
        {
            Trace.TraceWarning($"Sundew.GetText: {usage} is the Source of a Binding without a XAML root, so nothing keeps the translation alive.");
        }

        return live;
    }

    private static BindingMode GetSourceMode(ExtensionUsage usage, BindingMode mode)
    {
        if (mode is BindingMode.TwoWay or BindingMode.OneWayToSource)
        {
            Trace.TraceWarning($"Sundew.GetText: {usage} is the Source of a Binding with Mode={mode}, but a translation cannot be written back, so it is bound OneWay.");
            return BindingMode.OneWay;
        }

        return mode == BindingMode.Default ? BindingMode.OneWay : mode;
    }

    private static ILocalized Track(ILocalized live)
    {
        LiveObjectCreated?.Invoke(live);
        return live;
    }

    private static MultiBinding Track(MultiBinding multiBinding)
    {
        if (multiBinding.Converter is { } converter)
        {
            LiveObjectCreated?.Invoke(converter);
        }

        return multiBinding;
    }

    private static void Keep(object owner, object value)
    {
        var values = KeepAlive.GetValue(owner, static _ => new List<object>());
        lock (values)
        {
            values.Add(value);
        }
    }
}
