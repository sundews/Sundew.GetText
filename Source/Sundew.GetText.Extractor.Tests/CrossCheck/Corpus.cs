// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Corpus.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Tests.CrossCheck;

using System.Collections.Generic;

/// <summary>
/// The call shapes of the cross-check: compiled with the generator and run, each call gives the key the run time looks up;
/// sgx extracts the same file (copied to the output folder) from syntax. Every call here must give the same key both ways.
/// </summary>
internal static class Corpus
{
    /// <summary>A context constant.</summary>
    public const string Menu = "Menu";

    /// <summary>A text constant.</summary>
    public const string Files = "files";

    /// <summary>
    /// Runs every call.
    /// </summary>
    /// <param name="manager">The manager.</param>
    /// <returns>The live objects.</returns>
    public static IEnumerable<object> Run(LocalizationManager manager)
    {
        var name = "Kim";
        var user = new CorpusUser();
        CorpusUser? maybe = user;
        var n = 3;
        long count = 2;
        var size = 1.5;
        yield return L("Open");
        yield return L($"Hello {name}");
        yield return L($"Hello {user.Name}");
        yield return L($"Hello {maybe?.Name}");
        yield return L($"Hello {maybe!.Name} again");
        yield return L($"{(int)size} items");
        yield return L($"{size,10:N1} MB");
        yield return L($"{size,-6} left");
        yield return L($"{name} and {name} twice");
        yield return L($"{n + 1} next");
        yield return L($"{1} literal");
        yield return L($"Nested {"constant"} text");
        yield return L($"All {Files}");
        yield return L($"Done");
        yield return L($"{{x}} {n}");
        yield return L("a" + "b");
        yield return L("""Raw {braces}""");
        yield return L($$"""Raw {n} {{name}}""");
        yield return L($"Part {n}" + $" and {name}");
        yield return LC("Menu", "Open");
        yield return LC(Menu, $"Open {name}");
        yield return LN("One file", "{0} files", count);
        yield return LN($"{count} file", $"{count} files", count);
        yield return LN("One file", $"{count} files", count);
        yield return LNC("Disk", "One file", $"{count} files", count);
        yield return LNC("Disk", $"{count} file", $"{count} files in {name}", count);
        yield return Texts.For(manager).L("Via for");
        yield return manager.Text(Texts.Domain, "Manager text");
        yield return manager.Text(Texts.Domain, $"Manager {name}");
        yield return manager.Particular(Texts.Domain, "Menu", "Close");
        yield return manager.Plural(Texts.Domain, "One", "Many", count);
        yield return manager.ParticularPlural(Texts.Domain, "Disk", "One", $"{count} many", count);
        yield return manager.Format(Texts.Domain, $"Format {name}");
        yield return manager.Format(Texts.Domain, "Plain format {0}");
        yield return manager.ParticularFormat(Texts.Domain, "Menu", $"Particular {name}");
        yield return manager.Text(Localizable("Marked"));
        yield return manager.Text(Localizable("Short", "Marked in context"));
        yield return LC(context: "Menu", "Named context");
        yield return LN("Named one", pluralText: "Named many", count);
        yield return manager.Text(domain: "Other", "Named domain");
        yield return manager.Particular("Other", context: "Menu", "Named context in a domain");
    }
}
