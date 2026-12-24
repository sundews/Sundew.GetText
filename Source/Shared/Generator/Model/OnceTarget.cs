// --------------------------------------------------------------------------------------------------------------------
// <copyright file="OnceTarget.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Xaml.Generator.Model;

using Sundew.GetText.Xaml.Generator.Xaml;

/// <summary>
/// A target whose text is translated once, because it cannot be bound (SGT3023).
/// </summary>
/// <param name="Target">The target, as the XAML names it.</param>
/// <param name="Name">The property for messages, such as <c>DataTrigger.Value</c>.</param>
/// <param name="IsTriggerValue">Whether it is the Value of a WPF trigger or Condition, else it is a plain CLR property.</param>
internal sealed record OnceTarget(XamlTarget Target, string Name, bool IsTriggerValue);
