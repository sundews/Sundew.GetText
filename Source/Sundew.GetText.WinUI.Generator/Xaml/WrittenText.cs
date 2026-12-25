// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WrittenText.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Generator.Xaml;

/// <summary>
/// What the generator and sgx say about a binding where a text must be written.
/// </summary>
internal static class WrittenText
{
    /// <summary>
    /// What to write for a plural made in C#.
    /// </summary>
    public const string PluralFromCode = "use {x:Bind ViewModel.Files.Text, Mode=OneWay} instead of {Plural}";

    /// <summary>
    /// Describes why a text cannot be bound, and what to write instead.
    /// </summary>
    /// <param name="isPlural">Whether it is a text of a plural.</param>
    /// <param name="property">The property, Text or PluralText, or an empty text when the binding is not named.</param>
    /// <returns>The description.</returns>
    public static string DescribeBound(bool isPlural, string property)
    {
        return (property.Length == 0 ? "the text" : property) + " is the source text and cannot be bound; "
            + (isPlural ? "for a finished plural from C#, " + PluralFromCode : "bind sgt:Localizations.Value on the element instead");
    }
}
