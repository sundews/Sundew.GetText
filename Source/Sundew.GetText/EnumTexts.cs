// --------------------------------------------------------------------------------------------------------------------
// <copyright file="EnumTexts.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;

/// <summary>
/// The translatable texts of the enums marked with <see cref="LocalizedEnumAttribute"/>, registered by generated module initializers.
/// </summary>
/// <remarks>
/// Neither table roots the assembly that declares an enum, so a collectible plugin can unload. Under JIT a module initializer runs only
/// when code of its module runs, so a lookup of an enum whose module has not run yet runs its module initializer once and retries;
/// under NativeAOT every module initializer has run at startup, so both give the same answer.
/// </remarks>
public static class EnumTexts
{
    private static readonly ConditionalWeakTable<Type, Func<Enum, LocalizableText>> BoxedLookups = new ConditionalWeakTable<Type, Func<Enum, LocalizableText>>();
    private static readonly ConditionalWeakTable<Type, object> TriedModules = new ConditionalWeakTable<Type, object>();
    private static readonly object Tried = new object();

    /// <summary>
    /// Registers the texts of an enum. Called by generated module initializers; the last registration wins.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="lookup">Gets the text of a value.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void Register<TEnum>(Func<TEnum, LocalizableText> lookup)
        where TEnum : struct, Enum
    {
        if (lookup is null)
        {
            throw new ArgumentNullException(nameof(lookup));
        }

        EnumLookup<TEnum>.Lookup = lookup;
        Func<Enum, LocalizableText> boxedLookup = value => lookup((TEnum)value);
        lock (BoxedLookups)
        {
            BoxedLookups.AddOrUpdate(typeof(TEnum), boxedLookup);
        }
    }

    /// <summary>
    /// Gets the registered text of an enum value.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="text">The text, with the enum's domain and context.</param>
    /// <returns><see langword="true"/> if the enum has registered texts; otherwise, <see langword="false"/>.</returns>
    public static bool TryGet<TEnum>(TEnum value, out LocalizableText text)
        where TEnum : struct, Enum
    {
        var lookup = EnumLookup<TEnum>.Lookup;
        if (lookup is null && RunModuleConstructorOnce(typeof(TEnum)))
        {
            lookup = EnumLookup<TEnum>.Lookup;
        }

        if (lookup is null)
        {
            text = default;
            return false;
        }

        text = lookup(value);
        return true;
    }

    /// <summary>
    /// Gets the registered text of a boxed enum value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="text">The text, with the enum's domain and context.</param>
    /// <returns><see langword="true"/> if the enum has registered texts; otherwise, <see langword="false"/>.</returns>
    public static bool TryGet(Enum value, out LocalizableText text)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        var type = value.GetType();
        if (!BoxedLookups.TryGetValue(type, out var lookup) && (!RunModuleConstructorOnce(type) || !BoxedLookups.TryGetValue(type, out lookup)))
        {
            text = default;
            return false;
        }

        text = lookup(value);
        return true;
    }

    private static bool RunModuleConstructorOnce(Type type)
    {
        if (!RuntimeFeature.IsDynamicCodeSupported)
        {
            return false;
        }

        lock (TriedModules)
        {
            if (TriedModules.TryGetValue(type, out _))
            {
                return false;
            }

            TriedModules.Add(type, Tried);
        }

        try
        {
            RuntimeHelpers.RunModuleConstructor(type.Module.ModuleHandle);
            return true;
        }
        catch (TypeInitializationException exception)
        {
            Trace.TraceError($"Sundew.GetText: the module initializer of {type.Assembly.GetName().Name} failed: {exception}");
            return false;
        }
    }

    private static class EnumLookup<TEnum>
        where TEnum : struct, Enum
    {
        private static Func<TEnum, LocalizableText>? lookup;

        public static Func<TEnum, LocalizableText>? Lookup
        {
            get => Volatile.Read(ref lookup);
            set => Volatile.Write(ref lookup, value);
        }
    }
}
