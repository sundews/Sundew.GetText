// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Program.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Development.AotTester;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Sundew.Base.Notifications;
using Sundew.GetText.Development.SampleLibrary;
using Sundew.GetText.Loaders;
using Sundew.GetText.Plural;

/// <summary>
/// The NativeAOT smoke test (design 8.4): prints a PASS or FAIL line per check and returns 0 only when every check passed.
/// </summary>
public static class Program
{
    private const string AppBretonFormula = "n==0 ? 0 : n==1 ? 1 : n<=5 ? 2 : 3";
    private const string LibraryBretonFormula = "n%10==1 ? 0 : n%10==2 ? 1 : 2";
    private const int UnreferencedCount = 10_000;
    private const string Koi8Domain = "AotKoi8";
    private const string LateDomain = "AotLate";
    private const string Koi8Resource = "Test_KOI8-R.mo";
    private const string RegisterCodePages = "Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)";
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private static readonly bool Invariant = IsInvariant();
    private static int failures;

    public static int Main()
    {
        // 0. The first statement: module initializers have run (at startup under NativeAOT) and must not have created Default (review 9).
        CultureInfo.CurrentUICulture = GetCulture("da-DK");
        Check("0 Default is created from the CurrentUICulture set in Main", () => LocalizationManager.Default.Culture.Name, "da-DK");
        Console.WriteLine($"INFO InvariantGlobalization={Invariant}, dynamic code supported={RuntimeFeature.IsDynamicCodeSupported}");

        // 5 (first part). Before any code of the library ran: under NativeAOT its module initializer ran at startup.
        Check("5 GetEnumString of a boxed library enum before any library code ran", () => LocalizationManager.Current.GetEnumString((Enum)Connection.Disconnected), "Ikke forbundet");

        // 1. The generated module initializers registered the app's and the library's embedded catalogs.
        Check("1 the app's domain translates Open", () => L("Open").Value, "Åbn");
        Check("1 the library's domain translates Open differently", () => FileDialog.OpenTitle().Value, "Åbn fil");

        CheckLookups();
        CheckLiveSwitching();
        CheckFallback();
        CheckFormatting();
        CheckPluralRules();
        CheckCollection();
        CheckCrossThread();
        CheckScope();
        CheckCodePages();
        CheckInvariantGlobalization();
        CheckThrowingListener();
        CheckCountHoles();
        CheckLocalizationInvalidated();
        CheckNamedMsgIds();

        Console.WriteLine(failures == 0 ? "ALL PASSED" : $"{failures} CHECK(S) FAILED");
        return failures == 0 ? 0 : 1;
    }

    private static void CheckLookups()
    {
        // 2. Text, context, plural and context plural.
        var current = LocalizationManager.Current;
        current.Culture = GetCulture("da");
        Check("2 context", () => LC("Menu", "Open").Value, "Åbn (menu)");
        current.Culture = GetCulture("ru");
        var forms = new Dictionary<long, string> { [1] = "{0} файл", [2] = "{0} файла", [5] = "{0} файлов", [21] = "{0} файл", [-22] = "{0} файла" };
        foreach (var pair in forms)
        {
            var count = pair.Key;
            Check($"2 Russian plural of {count}", () => LN($"{count} file", $"{count} files", count).Value, string.Format(current.Culture, pair.Value, count));
        }

        var disk = 22;
        Check("2 context plural", () => LNC("Disk", $"{disk} file", $"{disk} files", disk).Value, string.Format(current.Culture, "{0} файла на диске", disk));
    }

    private static void CheckLiveSwitching()
    {
        // 3. A listened text updates on a switch and back; a text without listeners is current on read.
        var current = LocalizationManager.Current;
        current.Culture = GetCulture("da");
        var listened = L("Open");
        var notified = new List<string>();
        listened.PropertyChanged += (_, _) => notified.Add(listened.Value);
        var silent = L("Save");
        _ = silent.Value;

        current.Culture = GetCulture("fr");
        Check("3 a listened text follows a switch", () => listened.Value, "Ouvrir");
        Check("3 a text without listeners is current on read", () => silent.Value, "Enregistrer");
        current.Culture = GetCulture("da");
        Check("3 a listened text follows the switch back", () => string.Join("|", notified), "Ouvrir|Åbn");
    }

    private static void CheckFallback()
    {
        // 4. fr-CA falls back to fr; an unknown culture gives the msgid.
        var current = LocalizationManager.Current;
        current.Culture = GetCulture("fr-CA");
        Check("4 fr-CA falls back to fr", () => L("Open").Value, "Ouvrir");
        current.Culture = GetCulture("ja");
        Check("4 an unknown culture gives the msgid", () => L("Open").Value, "Open");
    }

    private static void CheckFormatting()
    {
        // 5. Formatting with the manager's culture, LocalizedFormat, the run-time API and enum texts.
        var current = LocalizationManager.Current;
        foreach (var (name, format) in new[] { ("da", "Saldo: {0:N2}"), ("fr", "Solde : {0:N2}") })
        {
            current.Culture = GetCulture(name);
#pragma warning disable SGT0008 // The literal hole is on purpose: the catalogs have the numbered msgid "Balance: {0}".
            Check($"5 formatted text in {name}", () => L($"Balance: {1234.5:N2}").Value, string.Format(current.Culture, format, 1234.5));
#pragma warning restore SGT0008
        }

        current.Culture = GetCulture("da");
        var user = "Kim";
        var signedIn = current.Format(Texts.Domain, $"Signed in as {user}");
        signedIn[0] = "Bo";
        Check("5 LocalizedFormat indexer", () => signedIn.Value, "Logget ind som Bo");
        var runtime = current.Format(Texts.Domain, null, "Signed in as {0}", 1);
        runtime[0] = "Kim";
        Check("5 run-time pattern Format", () => runtime.Value, "Logget ind som Kim");
        Check("5 GetFormattedString with a translated enum argument", () => current.GetFormattedString(Texts.Domain, null, "Status: {0}", new object?[] { Connection.Connected }), "Tilstand: Forbundet");
        var connection = current.EnumText(Connection.Disconnected);
        Check("5 LocalizedEnum", () => connection.Value, "Ikke forbundet");
        connection.Member = Connection.Connected;
        Check("5 LocalizedEnum member set", () => connection.Value, "Forbundet");
        Check("5 EnumTexts has the generated text of the library enum", () => EnumTexts.TryGet(Connection.Disconnected, out var text) ? text.Text : null, "Not connected");
    }

    private static void CheckPluralRules()
    {
        // 6. The app's br formula comes from a generated method, the library's from the closure compiler.
        var current = LocalizationManager.Current;
        current.Culture = GetCulture("br");
        foreach (var (count, expected) in new[] { (0L, "zero:0"), (1L, "one:1"), (3L, "few:3"), (7L, "many:7") })
        {
            Check($"6 app br plural of {count}", () => LN($"{count} file", $"{count} files", count).Value, expected);
        }

        foreach (var (count, expected) in new[] { (1L, "lib-one:1"), (2L, "lib-two:2"), (3L, "lib-other:3"), (11L, "lib-one:11") })
        {
            Check($"6 library br plural of {count}", () => FileDialog.FilesSelected(count).Value, expected);
        }

        Check("6 the app's formula was registered by generated code", () => PluralRules.GetSource(AppBretonFormula).ToString(), nameof(ResolutionSource.Registered));
        Check("6 the library's formula was compiled", () => PluralRules.GetSource(LibraryBretonFormula).ToString(), nameof(ResolutionSource.Compiled));
    }

    private static void CheckCollection()
    {
        // 7. Unreferenced texts, half of them listened to, are collected.
        var manager = new LocalizationManager(GetCulture("da"));
        var invocations = new StrongBox<int>();
        var references = CreateUnreferenced(manager, invocations);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Check("7 unreferenced texts are collected", () => CountAlive(references), 0);
        manager.Culture = GetCulture("fr");
        Check("7 a language change notifies no collected text", () => invocations.Value, 0);
    }

    private static void CheckCrossThread()
    {
        // 8. A change on a worker thread reaches a text created on a synchronization context on that context's thread.
        using var context = new SingleThreadSynchronizationContext();
        var manager = new LocalizationManager(GetCulture("da"));
        using var notified = new ManualResetEventSlim();
        var notifiedOn = -1;
        var text = context.Run(() =>
        {
            var created = manager.Text(Texts.Domain, "Open");
            created.PropertyChanged += (_, _) =>
            {
                notifiedOn = Environment.CurrentManagedThreadId;
                notified.Set();
            };
            return created;
        });

        Task.Run(() => manager.Culture = GetCulture("fr")).Wait(Timeout);
        Check("8 the change arrived within the timeout", () => notified.Wait(Timeout), true);
        Check("8 the change arrived on the context's thread", () => notifiedOn == context.ManagedThreadId, true);
        Check("8 the text switched", () => text.Value, "Ouvrir");
    }

    private static void CheckScope()
    {
        // 9. A Use() scope flows into Task.Run and closes.
        var manager = new LocalizationManager(GetCulture("fr"));
        LocalizationManager? inside;
        using (manager.Use())
        {
            inside = Task.Run(() => LocalizationManager.Current).Result;
        }

        Check("9 the scope flows into Task.Run", () => ReferenceEquals(inside, manager), true);
        Check("9 the scope closes", () => ReferenceEquals(LocalizationManager.Current, LocalizationManager.Default), true);
    }

    private static void CheckCodePages()
    {
        // 10. Code pages are opt in (decision 4): run before anything in this process registers CodePagesEncodingProvider.
        Check(
            "10 a KOI8-R catalog without the code page provider fails and says how to register it",
            () =>
            {
                try
                {
                    _ = LoadKoi8Catalog();
                    return "loaded";
                }
                catch (CatalogLoadingException exception)
                {
                    return exception.Message.Contains(RegisterCodePages, StringComparison.Ordinal) ? "says how to register" : exception.Message;
                }
            },
            "says how to register");

        // The registry swallows the failure (traced), the lookup gives the msgid, and CatalogLoadFailed reports it (decision 2).
        var owner = new Owner();
        var failures = new List<string>();
        LocalizationManager.CatalogLoadFailed.Subscribe(
            (failed, _, _) =>
            {
                if (failed.Domain == Koi8Domain)
                {
                    failures.Add(failed.CultureName + " " + failed.Exception.GetType().Name);
                }

                return default;
            },
            owner);
        using (LocalizationManager.RegisterCatalogs(Koi8Domain, new Koi8Source()))
        {
            var manager = new LocalizationManager(GetCulture("ru-RU"));
            Check("10 the registry gives the msgid when the KOI8-R catalog fails", () => manager.GetString(Koi8Domain, "test"), "test");
            Check("10 the registry reports the KOI8-R failure through CatalogLoadFailed", () => string.Join("|", failures), "ru-RU " + nameof(CatalogLoadingException));
        }

        GC.KeepAlive(owner);

        // The app opts in to the code page encodings, as the exception message says.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        Check(
            "10 after the app registers the provider, the KOI8-R catalog loads",
            () =>
            {
                var catalog = LoadKoi8Catalog();
                return catalog.GetString("test") + "|" + catalog.GetPluralString("{0} minute", "{0} minutes", 5);
            },
            "тест|5 минут");
    }

    private static void CheckInvariantGlobalization()
    {
        // 11. Under InvariantGlobalization plural forms come from the headers and fr-CA still reaches fr.
        if (!Invariant)
        {
            Console.WriteLine("SKIP 11 InvariantGlobalization is off; steps 2, 4 and 6 ran with culture data");
            return;
        }

        var manager = new LocalizationManager(GetCulture("ru-RU"));
        Check("11 invariant: Russian plural form from the header", () => manager.GetPluralString(Texts.Domain, "{0} file", "{0} files", 22), "22 файла");
        manager.Culture = GetCulture("fr-CA");
        Check("11 invariant: fr-CA falls back to fr", () => manager.GetString(Texts.Domain, "Open"), "Ouvrir");
    }

    private static void CheckThrowingListener()
    {
        // 12. A throwing PropertyChanged handler: the setter throws afterwards and the other texts switched (design 5.4).
        var manager = new LocalizationManager(GetCulture("da"));
        var first = manager.Text(Texts.Domain, "Open");
        var throwing = manager.Text(Texts.Domain, "Save");
        var last = manager.Text(Texts.Domain, "Close");
        var notified = new List<string>();
        first.PropertyChanged += (_, _) => notified.Add(first.Value);
        throwing.PropertyChanged += (_, _) => throw new InvalidOperationException("listener");
        last.PropertyChanged += (_, _) => notified.Add(last.Value);
        string? thrown = null;
        try
        {
            manager.Culture = GetCulture("fr");
        }
        catch (InvalidOperationException exception)
        {
            thrown = exception.Message;
        }

        Check("12 the setter rethrows the listener's exception", () => thrown, "listener");
        Check("12 the other texts switched and were notified", () => string.Join("|", notified), "Ouvrir|Fermer");
        Check("12 the culture stays changed", () => manager.Culture.Name, "fr");
    }

    private static void CheckCountHoles()
    {
        // 13. The holes written like the count follow Count (decision 3); ja has no catalog, so the English msgids show.
        var manager = new LocalizationManager(GetCulture("ja"));
        using (manager.Use())
        {
            var done = 2;
            var total = 1;
            var files = LN($"{done} of {total} file", $"{done} of {total} files", total);
            Check("13 an interpolated plural before Count is set", () => files.Value, "2 of 1 file");
            files.Count = 9;
            Check("13 the hole written like the count follows Count", () => files.Value, "2 of 9 files");
            var twice = LN($"{total} of {total} file", $"{total} of {total} files", total);
            twice.Count = 9;
            Check("13 every hole written like the count follows Count", () => twice.Value, "9 of 9 files");
        }
    }

    private static void CheckLocalizationInvalidated()
    {
        // 14. LocalizationInvalidated refreshes the live texts on a culture change and on a late registration of a looked-up domain;
        // LanguageChanged is raised for culture changes only (decision 8).
        var manager = new LocalizationManager(GetCulture("da"));
        var owner = new Owner();
        var order = new List<string>();
        var text = manager.Text(LateDomain, "Open");
        Check("14 a domain without catalogs gives the msgid", () => text.Value, "Open");
        text.PropertyChanged += (_, _) => order.Add("Text " + text.Value);
        manager.LocalizationInvalidated.Subscribe(
            (invalidated, _, _) =>
            {
                order.Add(("Invalidated " + invalidated.Reason + " " + string.Join(",", invalidated.Domains)).TrimEnd());
                return default;
            },
            owner);
        manager.LanguageChanged.Subscribe(
            (_, _, _) =>
            {
                order.Add("LanguageChanged");
                return default;
            },
            owner);

        using (LocalizationManager.RegisterCatalogs(LateDomain, new EmbeddedCatalogSource(typeof(Program).Assembly)))
        {
            Check("14 a late registration raises LocalizationInvalidated, not LanguageChanged", () => string.Join("|", order), "Text Åbn|Invalidated CatalogsChanged " + LateDomain);
            order.Clear();
            manager.Culture = GetCulture("fr");
            Check("14 a culture change raises LocalizationInvalidated before LanguageChanged", () => string.Join("|", order), "Text Ouvrir|Invalidated CultureChanged|LanguageChanged");
        }

        GC.KeepAlive(owner);
    }

    private static void CheckNamedMsgIds()
    {
        // 15. Named msgids: the shorthand looks up {done} of {total} files, the translation may reorder the names, the code's alignment and
        // format apply instead of the translator's, every plural form is converted, and an untranslated text shows with the code's format.
        var current = LocalizationManager.Current;
        current.Culture = GetCulture("da");
        var done = 2;
        var total = 7;
        var size = 1234.56;
        var dir = "C:";
        Check("15 a translation that reorders the names", () => L($"{done} of {total} files copied").Value, "7 filer, 2 kopieret");
        Check("15 the code's format applies, not the translator's", () => L($"{size:N1} MB free").Value, string.Format(current.Culture, "{0:N1} MB ledig", size));
        foreach (var (count, form) in new[] { (1L, "{1}: {0} fil"), (3L, "{1}: {0} filer") })
        {
            Check($"15 named plural form of {count}", () => LN($"{count} file in {dir}", $"{count} files in {dir}", count).Value, string.Format(current.Culture, form, count, dir));
        }

        var copied = L($"{done} of {total} files copied");
        _ = copied.Value;
        current.Culture = GetCulture("ja");
        Check("15 an untranslated named msgid shows with the code's alignment and format", () => L($"{size,10:N1} MB free").Value, string.Format(current.Culture, "{0,10:N1} MB free", size));
        Check("15 a live named text follows a switch", () => copied.Value, "2 of 7 files copied");
    }

    private static Catalog LoadKoi8Catalog()
    {
        using var stream = typeof(Program).Assembly.GetManifestResourceStream(Koi8Resource)!;
        return new Catalog(new MoLoader(stream), GetCulture("ru-RU"));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<LocalizedText>[] CreateUnreferenced(LocalizationManager manager, StrongBox<int> invocations)
    {
        var references = new WeakReference<LocalizedText>[UnreferencedCount];
        PropertyChangedEventHandler handler = (_, _) => Interlocked.Increment(ref invocations.Value);
        for (var i = 0; i < references.Length; i++)
        {
            var text = manager.Text(Texts.Domain, "Open");
            if (i % 2 == 0)
            {
                text.PropertyChanged += handler;
            }

            references[i] = new WeakReference<LocalizedText>(text);
        }

        return references;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int CountAlive(WeakReference<LocalizedText>[] references)
    {
        return references.Count(x => x.TryGetTarget(out _));
    }

    private static bool IsInvariant()
    {
        if (AppContext.TryGetSwitch("System.Globalization.Invariant", out var invariant) && invariant)
        {
            return true;
        }

        try
        {
            // en-US can be special-cased by the runtime, so a culture that only culture data provides is probed.
            return CultureInfo.GetCultureInfo("da-DK").TwoLetterISOLanguageName == "iv";
        }
        catch (CultureNotFoundException)
        {
            return true;
        }
    }

    private static CultureInfo GetCulture(string name)
    {
        // Under InvariantGlobalization only the invariant culture is predefined; apps create the others like this (design 7).
        return Invariant ? CultureInfo.GetCultureInfo(name, predefinedOnly: false) : CultureInfo.GetCultureInfo(name);
    }

    private static void Check<T>(string name, Func<T> actual, T expected)
    {
        try
        {
            var value = actual();
            if (EqualityComparer<T>.Default.Equals(value, expected))
            {
                Console.WriteLine("PASS " + name);
                return;
            }

            Console.WriteLine($"FAIL {name}: expected [{expected}] but was [{value}]");
        }
        catch (Exception exception)
        {
            Console.WriteLine($"FAIL {name}: {exception.GetType().Name}: {exception.Message}");
        }

        failures++;
    }

    /// <summary>
    /// Keeps the subscriptions of a check alive while the check holds it.
    /// </summary>
    private sealed class Owner : INotificationOwner
    {
        public Subscriptions TargetSubscriptions { get; } = new();
    }

    /// <summary>
    /// Loads the embedded KOI8-R catalog for ru-RU, as a catalog source of the registry.
    /// </summary>
    private sealed class Koi8Source : ICatalogSource
    {
        public Catalog? TryLoad(string domain, string cultureName) => cultureName == "ru-RU" ? LoadKoi8Catalog() : null;
    }
}
