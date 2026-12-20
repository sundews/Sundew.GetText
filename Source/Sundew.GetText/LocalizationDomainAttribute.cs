// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationDomainAttribute.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;

/// <summary>
/// Sets the catalog domain of an assembly: <c>[assembly: LocalizationDomain("MyLib")]</c>. Without it, the domain is the assembly name.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class LocalizationDomainAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizationDomainAttribute"/> class.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    public LocalizationDomainAttribute(string domain)
    {
        this.Domain = domain;
    }

    /// <summary>
    /// Gets the catalog domain.
    /// </summary>
    public string Domain { get; }
}
