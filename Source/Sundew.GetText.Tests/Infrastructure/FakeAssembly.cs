// --------------------------------------------------------------------------------------------------------------------
// <copyright file="FakeAssembly.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Infrastructure;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Text;

/// <summary>
/// An assembly with the embedded catalogs and the neutral language a test gives it. A source holds it weakly, so the test keeps it.
/// </summary>
internal sealed class FakeAssembly : Assembly
{
    private readonly string name = "Fake." + Guid.NewGuid().ToString("N");
    private readonly string? neutralLanguage;
    private readonly Dictionary<string, byte[]> resources;

    /// <summary>
    /// Initializes a new instance of the <see cref="FakeAssembly"/> class.
    /// </summary>
    /// <param name="neutralLanguage">The neutral language, or <see langword="null"/> for an assembly without the attribute.</param>
    /// <param name="catalogPaths">The catalog paths: a .po translates "Open" with its path, and a .mo is broken, so that loading it fails.</param>
    public FakeAssembly(string? neutralLanguage, params string[] catalogPaths)
    {
        this.neutralLanguage = neutralLanguage;
        this.resources = catalogPaths.ToDictionary(
            x => "Sundew.GetText.Catalogs/" + x,
            x => Encoding.UTF8.GetBytes(x.EndsWith(".po", StringComparison.OrdinalIgnoreCase)
                ? "msgid \"\"\nmsgstr \"Content-Type: text/plain; charset=UTF-8\\n\"\n\nmsgid \"Open\"\nmsgstr \"" + x + "\"\n"
                : "broken"));
    }

    /// <inheritdoc/>
    public override bool IsCollectible => false;

    /// <inheritdoc/>
    public override AssemblyName GetName() => new(this.name);

    /// <inheritdoc/>
    public override string[] GetManifestResourceNames() => this.resources.Keys.ToArray();

    /// <inheritdoc/>
    public override Stream? GetManifestResourceStream(string name) => this.resources.TryGetValue(name, out var content) ? new MemoryStream(content, false) : null;

    /// <inheritdoc/>
    public override object[] GetCustomAttributes(Type attributeType, bool inherit)
    {
        return attributeType == typeof(NeutralResourcesLanguageAttribute) && this.neutralLanguage != null
            ? new[] { new NeutralResourcesLanguageAttribute(this.neutralLanguage) }
            : (object[])Array.CreateInstance(attributeType, 0);
    }
}
