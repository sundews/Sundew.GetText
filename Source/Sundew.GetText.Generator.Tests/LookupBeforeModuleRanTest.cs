// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LookupBeforeModuleRanTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Generator.Tests;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Sundew.GetText.Generator.Tests.Infrastructure;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// Under JIT a module initializer runs only when code of its module runs, so a lookup can come before a library registered its catalogs and
/// enum texts (review 2). Each test compiles a library with embedded catalogs, loads it into a fresh collectible load context so that none of
/// its code has run, looks something up, and then checks that the registrations did not keep the unloaded context alive (review 11).
/// </summary>
public class LookupBeforeModuleRanTest
{
    private const string Library = """
        namespace Probe;

        using Sundew.GetText;

        [LocalizedEnum]
        public enum Connection
        {
            [Localized("Not connected")]
            Disconnected,
            Connected,
        }

        public static class FileDialog
        {
            public static string OpenTitle() => Texts.L("Open");
        }
        """;

    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da");

    [Test]
    public void TryGet_When_TheEnumsModuleHasNotRun_Then_TheLocalizedTextIsFound()
    {
        RunInFreshLibrary((assembly, domain) =>
        {
            var connection = assembly.GetType("Probe.Connection", true)!;

            EnumTexts.TryGet((Enum)Enum.ToObject(connection, 0), out var text).Should().BeTrue();

            text.Should().Be(new LocalizableText(domain, "Connection", "Not connected"));
        });
    }

    [Test]
    public void GetEnumString_When_TheEnumsModuleHasNotRun_Then_TheBoxedValueIsTranslated()
    {
        RunInFreshLibrary((assembly, _) =>
        {
            var connection = assembly.GetType("Probe.Connection", true)!;
            var manager = new LocalizationManager(Danish);

            manager.GetEnumString((Enum)Enum.ToObject(connection, 0)).Should().Be("Ikke forbundet");
            manager.GetEnumString((Enum)Enum.ToObject(connection, 1)).Should().Be("Forbundet");
        });
    }

    [Test]
    public void GetString_When_TheLibrarysModuleHasNotRun_Then_TheFirstCallIsTranslated()
    {
        RunInFreshLibrary((_, domain) =>
        {
            var manager = new LocalizationManager(Danish);

            manager.GetString(domain, "Open").Should().Be("Åbn");
        });
    }

    [Test]
    public void TryGetDomain_When_TheLibrarysModuleHasNotRun_Then_ItsDomainIsFound()
    {
        RunInFreshLibrary((_, domain) =>
        {
            LocalizationManager.TryGetDomain(domain, out var found).Should().BeTrue();

            found.Should().Be(domain);
        });
    }

    [Test]
    public void LiveText_When_CreatedBeforeTheLibrarysModuleRan_Then_ItIsTranslatedAndTheContextCanStillUnload()
    {
        RunInFreshLibrary((_, domain) =>
        {
            var manager = new LocalizationManager(Danish);
            var text = manager.Text(domain, "Open");
            text.PropertyChanged += (_, _) => { };

            text.Value.Should().Be("Åbn");
            manager.Culture = CultureInfo.GetCultureInfo("fr");
            text.Value.Should().Be("Open");
        });
    }

    private static void RunInFreshLibrary(Action<Assembly, string> check)
    {
        var context = Run(check);

        for (var i = 0; i < 20 && IsAlive(context); i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        IsAlive(context).Should().BeFalse("the registrations of an unloaded library must not keep its load context alive");
    }

    // Not inlined: in a Debug build the target that TryGetTarget returns would otherwise stay in a stack slot of the caller and keep the context alive.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsAlive(WeakReference<AssemblyLoadContext> reference)
    {
        return reference.TryGetTarget(out _);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<AssemblyLoadContext> Run(Action<Assembly, string> check)
    {
        var project = new TestProject(Library);
        var result = GeneratorHarness.Run(project);
        result.CompileErrors.Should().BeEmpty(HarnessResult.Describe(result.CompileErrors));
        var catalog = MoWriter.Write(
            "Content-Type: text/plain; charset=UTF-8\nPlural-Forms: nplurals=2; plural=(n != 1);\n",
            new[]
            {
                new KeyValuePair<string, string[]>("Open", new[] { "Åbn" }),
                new KeyValuePair<string, string[]>("Connection\u0004Not connected", new[] { "Ikke forbundet" }),
                new KeyValuePair<string, string[]>("Connection\u0004Connected", new[] { "Forbundet" }),
            });
        var resource = new ResourceDescription("Sundew.GetText.Catalogs/Locales/da/" + project.AssemblyName + ".mo", () => new MemoryStream(catalog), true);
        var context = new AssemblyLoadContext(project.AssemblyName, isCollectible: true);
        try
        {
            var assembly = result.LoadInto(context, new[] { resource });
            check(assembly, project.AssemblyName);
        }
        finally
        {
            context.Unload();
        }

        return new WeakReference<AssemblyLoadContext>(context);
    }
}
