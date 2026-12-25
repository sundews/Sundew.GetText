// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LocalizationManager.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Sundew.Base.Notifications;
using Sundew.GetText.Internal;

/// <summary>
/// Owns a current language, translates texts in it and gives out live translations that follow it.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Default"/> is the process-wide manager and <see cref="Current"/> the one code should use: the innermost <see cref="Use"/>
/// scope of the async flow, else <see cref="Default"/>. Apps switch language with <c>LocalizationManager.Current.Culture = culture</c>.
/// </para>
/// <para>
/// Catalogs are registered per domain with <see cref="RegisterCatalogs(string, ICatalogSource)"/>, shared by every manager and cached per
/// culture name. A lookup falls back from fr-CA to fr to the msgid. Formatting uses the manager's <see cref="Culture"/>.
/// </para>
/// <para>
/// The methods of the manager are the dynamic API: their texts may be known only at run time. The generated <c>L</c>, <c>LC</c>, <c>LN</c>
/// and <c>LNC</c> shorthand is the static, extractable one.
/// </para>
/// </remarks>
public sealed class LocalizationManager : INotifyPropertyChanged
{
    private const int UnknownMode = -1;
    private static readonly AsyncLocal<Scope?> Ambient = new AsyncLocal<Scope?>();
    private static readonly PropertyChangedEventArgs CultureChangedEventArgs = new PropertyChangedEventArgs(nameof(Culture));
    private static readonly PropertyChangedEventArgs CatalogModeChangedEventArgs = new PropertyChangedEventArgs(nameof(CatalogMode));
    private static readonly PropertyChangedEventArgs AvailableCulturesChangedEventArgs = new PropertyChangedEventArgs(nameof(AvailableCultures));
    private static LocalizationManager? defaultManager;
    private readonly object gate = new object();
    private readonly DelegateEvent<LocalizationInvalidated> liveValues = new DelegateEvent<LocalizationInvalidated>();
    private readonly DelegateEvent<LocalizationInvalidated> localizationInvalidated = new DelegateEvent<LocalizationInvalidated>();
    private readonly IsolatedNotify<LocalizationInvalidated> isolatedLocalizationInvalidated;
    private readonly DelegateEvent<LanguageChanged> languageChanged = new DelegateEvent<LanguageChanged>();
    private readonly IsolatedNotify<LanguageChanged> isolatedLanguageChanged;
    private readonly Dictionary<string, ICatalogSource>? catalogOverrides;
    private readonly ConcurrentDictionary<(string Domain, string CultureName), CatalogSet>? overrideCatalogs;
    private readonly ConcurrentDictionary<string, IReadOnlyCollection<string>>? overrideCultureNames;
    private readonly CatalogProperty<CatalogMode> catalogMode;
    private readonly CatalogProperty<IReadOnlyList<CultureInfo>> availableCultures;
    private int overrideMode = UnknownMode;
    private LanguageState state;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizationManager"/> class that uses the shared catalog registrations.
    /// </summary>
    /// <param name="culture">The initial culture.</param>
    public LocalizationManager(CultureInfo culture)
    {
        if (culture is null)
        {
            throw new ArgumentNullException(nameof(culture));
        }

        this.state = new LanguageState(culture, 0);
        this.isolatedLocalizationInvalidated = new IsolatedNotify<LocalizationInvalidated>(this.localizationInvalidated, static x => x.Errors, nameof(this.LocalizationInvalidated));
        this.isolatedLanguageChanged = new IsolatedNotify<LanguageChanged>(this.languageChanged, static x => x.Errors, nameof(this.LanguageChanged));
        this.catalogMode = new CatalogProperty<CatalogMode>(this.ComputeCatalogMode, static (left, right) => left == right);
        this.availableCultures = new CatalogProperty<IReadOnlyList<CultureInfo>>(this.ComputeAvailableCultures, static (left, right) => left.SequenceEqual(right));
        CatalogRegistry.AddManager(this);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizationManager"/> class whose catalogs of the specified domains come only from the
    /// specified sources instead of the shared registrations, for tests and previews. Other domains use the shared registrations.
    /// </summary>
    /// <remarks>
    /// Each catalog is loaded once per manager: unlike a registered source, an override does not follow changes of .po files.
    /// </remarks>
    /// <param name="culture">The initial culture.</param>
    /// <param name="catalogOverrides">The sources per domain.</param>
    public LocalizationManager(CultureInfo culture, IReadOnlyDictionary<string, ICatalogSource> catalogOverrides)
        : this(culture)
    {
        if (catalogOverrides is null)
        {
            throw new ArgumentNullException(nameof(catalogOverrides));
        }

        this.catalogOverrides = new Dictionary<string, ICatalogSource>(StringComparer.Ordinal);
        foreach (var pair in catalogOverrides)
        {
            this.catalogOverrides.Add(pair.Key, pair.Value ?? throw new ArgumentException($"The source of the domain '{pair.Key}' is null.", nameof(catalogOverrides)));
        }

        this.overrideCatalogs = new ConcurrentDictionary<(string Domain, string CultureName), CatalogSet>();
        this.overrideCultureNames = new ConcurrentDictionary<string, IReadOnlyCollection<string>>(StringComparer.Ordinal);
    }

    /// <summary>
    /// Occurs when <see cref="Culture"/>, <see cref="CatalogMode"/> or <see cref="AvailableCultures"/> changes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// For <see cref="Culture"/> it is raised on the thread that set it. For the other two it is raised on the thread that registered or removed
    /// catalogs, or on a thread of the thread pool when the reason was a .po file that the application follows or an assembly that is unloading,
    /// once the property has been read from this manager: whoever has not read it has nothing that is out of date.
    /// </para>
    /// <para>
    /// A subscriber that throws does not stop the others. For a culture change the <see cref="Culture"/> setter rethrows afterwards; for the other
    /// two the exception is only traced, because registrations run in module initializers.
    /// </para>
    /// <para>
    /// An ordinary strong event. Catalogs registered late raise <see cref="LocalizationInvalidated"/>, but not this event for
    /// <see cref="Culture"/>, so code that refreshes texts should listen to <see cref="LocalizationInvalidated"/>. Code that subscribes to a
    /// long-lived manager with <c>+=</c> must unsubscribe again, or use <see cref="LanguageChanged"/>, which does not keep its subscribers alive.
    /// </para>
    /// </remarks>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Occurs when a catalog source throws while it loads a catalog, for the shared registrations and for the catalog overrides of every
    /// manager. The sender is <see langword="null"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// An ordinary static event: it keeps its subscribers alive for as long as the process runs. A subscriber that should not live that long
    /// unsubscribes with <c>-=</c> and the same delegate, so it subscribes with a method or keeps the delegate in a field.
    /// </para>
    /// <para>
    /// The failure is also traced, and the lookup carries on without the catalog: a broken translation never breaks the application.
    /// </para>
    /// <para>
    /// Raised on the thread whose lookup loaded the catalog (the first lookup of the domain in that culture), after the failed result is
    /// cached, so a subscriber may translate. When a live translation loaded it, the event is raised after the translation computed its text
    /// and released its lock, so a subscriber may also wait for another thread or change the culture: a translation read by that change is
    /// computed again. A subscriber that throws does not stop the others; its exception is traced and not rethrown.
    /// </para>
    /// <para>
    /// The lookup does not wait for an <c>async</c> handler. As with any .NET event, such a handler must catch its own exceptions: one
    /// thrown after its first await is rethrown on its synchronization context or the thread pool, where it can end the process.
    /// </para>
    /// <para>
    /// Raised once per failed load. The result is cached per domain and culture name, so a failing source is asked again only after the
    /// registrations of its domain change. Two threads that load the same catalog for the first time at the same moment may both report it.
    /// </para>
    /// <para>
    /// Where an <see cref="EmbeddedCatalogSource"/> follows the .po files of the project (<see cref="CatalogMode.LivePo"/>), a file that is saved
    /// with an error is reported too, once and on a thread of the thread pool; the texts it had before stay until it is saved without the error.
    /// </para>
    /// <para>
    /// A source that throws while <see cref="AvailableCultures"/> or <see cref="GetAvailableCultures"/> asks it for its cultures is reported in the
    /// same way, with an empty <see cref="Sundew.GetText.CatalogLoadFailed.CultureName"/>.
    /// </para>
    /// </remarks>
    public static event EventHandler<CatalogLoadFailed>? CatalogLoadFailed
    {
        add => CatalogRegistry.LoadFailed += value;
        remove => CatalogRegistry.LoadFailed -= value;
    }

    /// <summary>
    /// Gets the process-wide manager, created on first use with <see cref="CultureInfo.CurrentUICulture"/>.
    /// </summary>
    public static LocalizationManager Default
    {
        get
        {
            var manager = Volatile.Read(ref defaultManager);
            if (manager != null)
            {
                return manager;
            }

            Interlocked.CompareExchange(ref defaultManager, new LocalizationManager(CultureInfo.CurrentUICulture), null);
            return Volatile.Read(ref defaultManager)!;
        }
    }

    /// <summary>
    /// Gets the manager of the innermost open <see cref="Use"/> scope of this async flow, or else <see cref="Default"/>.
    /// </summary>
    public static LocalizationManager Current => Scope.FirstOpen(Ambient.Value)?.Manager ?? Default;

    /// <summary>
    /// Gets or sets the culture. Setting a different instance raises <see cref="LocalizationInvalidated"/> (which refreshes every live
    /// translation of this manager first, then notifies its other subscribers), then <see cref="LanguageChanged"/> and then
    /// <see cref="PropertyChanged"/> for <see cref="Culture"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every live translation, observer and subscriber of <see cref="LocalizationInvalidated"/> and <see cref="LanguageChanged"/> is notified
    /// even when one of them throws (only the later <c>PropertyChanged</c> handlers of the same translation are skipped, as with any .NET
    /// event); the setter rethrows afterwards (the exception itself when only one listener threw, otherwise an
    /// <see cref="AggregateException"/>), and the culture stays changed.
    /// </para>
    /// <para>
    /// A listener that sets the culture again while a change is delivered supersedes it: the newer change is delivered completely, and
    /// <see cref="LanguageChanged"/> and <see cref="PropertyChanged"/> are then not raised for the older one. The subscribers of
    /// <see cref="LocalizationInvalidated"/> after that listener still get the older change, after the newer one.
    /// </para>
    /// <para>
    /// The setter does not wait for subscribers that continue asynchronously; <see cref="SetCultureAsync"/> does.
    /// </para>
    /// </remarks>
    public CultureInfo Culture
    {
        get
        {
            return this.State.Culture;
        }

        set
        {
            if (value is null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            if (this.TryChangeCulture(value, out var version))
            {
                var errors = new ErrorCollector();
                this.RaiseCultureChanged(value, version, errors, CancellationToken.None);
                errors.ThrowIfAny();
            }
        }
    }

    /// <summary>
    /// Gets how the catalogs of the application are used, so that an application can show that it runs on .po files: compiled as in a normal build,
    /// or from .po files, which a build for translators embeds and follows.
    /// </summary>
    /// <remarks>
    /// <para>
    /// It answers for the application as a whole: the highest value among the registered catalogs of every domain, whichever assembly
    /// registered them, and the catalog overrides of this manager.
    /// </para>
    /// <para>
    /// An <see cref="EmbeddedCatalogSource"/> counts as <see cref="Sundew.GetText.CatalogMode.LivePo"/> while its assembly says where its .po files
    /// lie, they are on this machine and the source is registered, and as <see cref="Sundew.GetText.CatalogMode.Po"/> when the files are not there or are
    /// not followed. A <see cref="FolderCatalogSource"/> counts as <see cref="Sundew.GetText.CatalogMode.Po"/> when it has a .po file for the domain. Any
    /// other source counts as <see cref="Sundew.GetText.CatalogMode.Compiled"/>, because it cannot tell.
    /// </para>
    /// <para>
    /// Only names of resources and files are read, on the first read and after registrations changed: no catalog is loaded and no file is watched
    /// for the answer. Whether files can be followed shows when the first of them is watched, at the first lookup; if they cannot, the property
    /// changes to <see cref="Sundew.GetText.CatalogMode.Po"/>.
    /// </para>
    /// <para>
    /// <see cref="PropertyChanged"/> is raised when a registration, or its removal, changes the value. Catalogs of the assemblies that the application
    /// references are registered when the application starts, so the value is right before the first text is translated.
    /// </para>
    /// </remarks>
    public CatalogMode CatalogMode => this.catalogMode.Get();

    /// <summary>
    /// Gets the cultures the application can be switched to, sorted by name, for a language menu: those with a catalog in any domain, and the
    /// language the msgids are written in.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A culture is listed when setting <see cref="Culture"/> to it finds a catalog of its own, one of a library included; use
    /// <see cref="GetAvailableCultures"/> with the domain of the application when its libraries have more languages than it has. Regions without a
    /// catalog are not listed: with a catalog for da, the list has da and not da-DK, whose texts are those of da. An empty or barely translated
    /// catalog counts like any other, because no catalog is loaded for the list. A folder or file whose name is not that of a language that .NET, ISO
    /// 639-1 or gettext knows is not taken for a culture.
    /// </para>
    /// <para>
    /// The msgids have no catalog. Their language is the neutral language of the assembly that embeds the catalogs of the domain
    /// (<c>&lt;NeutralLanguage&gt;</c> in the project, which gives the <see cref="System.Resources.NeutralResourcesLanguageAttribute"/>). An assembly
    /// without it adds nothing: set it, or append the language to the list. It is left out when the list has a culture it falls back to:
    /// en-US is listed beside en-GB, but not beside en. Libraries add their languages like the application does.
    /// </para>
    /// <para>
    /// For the domains of its catalog overrides, the manager lists the cultures of the override instead of the registered ones.
    /// </para>
    /// <para>
    /// The list cannot be changed and stays the same instance until it has other cultures; then <see cref="PropertyChanged"/> is raised. That is after
    /// catalogs were registered or removed, and, in an application that follows the .po files it was built from
    /// (<see cref="Sundew.GetText.CatalogMode.LivePo"/>), after a .po file was added or deleted; reading the property starts to watch their folders. The files of a
    /// <see cref="FolderCatalogSource"/> are not watched. Under InvariantGlobalization the list is empty unless
    /// <c>&lt;PredefinedCulturesOnly&gt;false&lt;/PredefinedCulturesOnly&gt;</c> allows the application to create cultures.
    /// </para>
    /// </remarks>
    public IReadOnlyList<CultureInfo> AvailableCultures => this.availableCultures.Get();

    /// <summary>
    /// Gets the event raised after the culture changed, after <see cref="LocalizationInvalidated"/>. It does not keep its subscribers alive.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Raised for culture changes only, not when catalogs are registered late; subscribe to <see cref="LocalizationInvalidated"/> to refresh
    /// texts, and to this event for work that depends on the language only.
    /// </para>
    /// <para>
    /// A subscriber that throws does not stop the others; the <see cref="Culture"/> setter rethrows its exception afterwards. The setter does
    /// not await a subscriber that does not complete synchronously; an exception it throws after its first await is traced, not rethrown.
    /// <see cref="SetCultureAsync"/> awaits such a subscriber, rethrows its exception and passes its cancellation token to the subscribers.
    /// </para>
    /// </remarks>
    [CLSCompliant(false)]
    public INotify<LanguageChanged> LanguageChanged => this.isolatedLanguageChanged;

    /// <summary>
    /// Gets the event raised when the texts of this manager may have changed: after its culture changed (before <see cref="LanguageChanged"/>),
    /// and after a catalog registration changed a domain that has been looked up. It does not keep its subscribers alive.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The live translations of the manager listen to it and are refreshed first, before the other subscribers. Subscribe to it to refresh
    /// texts yourself; subscribe to <see cref="LanguageChanged"/> for work that depends on the language only.
    /// </para>
    /// <para>
    /// A subscriber that throws does not stop the others. For a culture change the <see cref="Culture"/> setter rethrows afterwards; for a
    /// catalog change the exception is only traced, because registrations run in module initializers.
    /// </para>
    /// <para>
    /// The setter does not await a subscriber that does not complete synchronously, so one that continues on a UI thread cannot deadlock a
    /// change made on it; an exception it throws after its first await is traced, not rethrown. A catalog change does not await it either.
    /// <see cref="SetCultureAsync"/> awaits such a subscriber, rethrows its exception and passes its cancellation token to the subscribers.
    /// </para>
    /// <para>
    /// A manager whose catalog overrides cover a domain is not invalidated when the shared registrations of that domain change.
    /// </para>
    /// </remarks>
    [CLSCompliant(false)]
    public INotify<LocalizationInvalidated> LocalizationInvalidated => this.isolatedLocalizationInvalidated;

    /// <summary>
    /// Gets or sets a value indicating whether a culture change also sets <see cref="CultureInfo.CurrentUICulture"/> of the setting thread
    /// and <see cref="CultureInfo.DefaultThreadCurrentUICulture"/>.
    /// </summary>
    /// <remarks>
    /// An <c>async</c> method that changes the culture, by <see cref="Culture"/> or <see cref="SetCultureAsync"/>, changes
    /// <see cref="CultureInfo.CurrentUICulture"/> only for itself: when it returns to its caller, .NET gives the caller its own back.
    /// <see cref="CultureInfo.DefaultThreadCurrentUICulture"/> stays changed, but counts only on a thread that has no UI culture of its own. To change
    /// the UI culture of the UI thread, change the culture in a method that is not <c>async</c>.
    /// </remarks>
    public bool SynchronizeUICulture { get; set; }

    /// <summary>
    /// Gets the current language.
    /// </summary>
    internal LanguageState State => Volatile.Read(ref this.state);

    /// <summary>
    /// Gets the event that live translations subscribe to, raised before the public subscribers of <see cref="LocalizationInvalidated"/> so
    /// that an application handler that throws cannot stop a live translation from being refreshed.
    /// </summary>
    internal DelegateEvent<LocalizationInvalidated> LiveValues => this.liveValues;

    /// <summary>
    /// Registers a catalog source for a domain, for every manager. Registering a source equal to one already registered for the domain
    /// changes nothing and does not throw. Called by the generated module initializers for the embedded catalogs.
    /// </summary>
    /// <remarks>
    /// When several sources are registered for a domain, the newest is asked first. When the domain has been looked up, every manager
    /// raises <see cref="LocalizationInvalidated"/> at once, which refreshes its live translations; <see cref="LanguageChanged"/> is not raised,
    /// because the language did not change, and <see cref="PropertyChanged"/> only for <see cref="CatalogMode"/> and
    /// <see cref="AvailableCultures"/>, when they changed. Disposing the token does the same, and so does a
    /// source whose catalogs change: an <see cref="EmbeddedCatalogSource"/> that follows the .po files of the project, when one is saved. That is
    /// raised on a thread of the thread pool.
    /// </remarks>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="source">The source.</param>
    /// <returns>A token that removes the source again when disposed.</returns>
    public static IDisposable RegisterCatalogs(string domain, ICatalogSource source)
    {
        return CatalogRegistry.Register(domain, source);
    }

    /// <summary>
    /// Gets the domain under which an assembly registered its embedded catalogs.
    /// </summary>
    /// <remarks>Used by the XAML packages of Sundew.GetText; not meant to be called by hand.</remarks>
    /// <param name="assemblyName">The simple name of the assembly.</param>
    /// <param name="domain">The domain.</param>
    /// <returns><see langword="true"/> if the assembly registered embedded catalogs; otherwise, <see langword="false"/>.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static bool TryGetDomain(string assemblyName, [NotNullWhen(true)] out string? domain)
    {
        if (assemblyName is null)
        {
            throw new ArgumentNullException(nameof(assemblyName));
        }

        return CatalogRegistry.TryGetDomain(assemblyName, out domain);
    }

    /// <summary>
    /// Changes the culture as setting <see cref="Culture"/> does, and returns a task that completes when the asynchronous subscribers of
    /// <see cref="LocalizationInvalidated"/> and <see cref="LanguageChanged"/> are done too.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Before the method returns, the language has changed and everyone has been notified on the calling thread, in the order of the setter: the
    /// live translations, <see cref="LocalizationInvalidated"/>, <see cref="LanguageChanged"/> and <see cref="PropertyChanged"/>. A subscriber runs up
    /// to its first await that has to wait, then the next one starts. The task waits for the rest of all of them together and blocks no
    /// thread. Each subscriber continues where its own await does: one that was started on the UI thread continues there.
    /// </para>
    /// <para>
    /// The exceptions of all who are notified end up in the task: the exception itself when there is only one, otherwise an
    /// <see cref="AggregateException"/> with all of them, also when several subscribers stop with an <see cref="OperationCanceledException"/>. For the
    /// subscribers of <see cref="LocalizationInvalidated"/> and <see cref="LanguageChanged"/> this includes the exceptions thrown after an await. The
    /// culture stays changed, and no subscriber is skipped.
    /// </para>
    /// <para>
    /// The task does not wait for an <c>async</c> handler of <see cref="PropertyChanged"/>, the manager's or a live translation's. As with any .NET event,
    /// such a handler must catch its own exceptions: one thrown after its first await is rethrown on its synchronization context or the thread
    /// pool, where it can end the process.
    /// </para>
    /// <para>
    /// When <paramref name="cancellationToken"/> is cancelled before the call, nothing changes and the task is cancelled. After that, the token only
    /// reaches the subscribers: the culture is not set back, every subscriber is still started and the task still waits for them.
    /// </para>
    /// <para>
    /// The task waits for the subscribers of its own change. A newer change, made while they still run, neither waits for them nor cancels them; a
    /// subscriber that takes long can compare the culture of the event with <see cref="Culture"/>. For the culture the manager already has, the task is
    /// completed and nothing is raised, also while subscribers of an earlier change still run.
    /// As with the setter, a subscriber that changes the culture again supersedes this change: <see cref="LanguageChanged"/> and
    /// <see cref="PropertyChanged"/> are then not raised for it. Let such a subscriber await its own call, so that this task waits for the newer
    /// change too.
    /// </para>
    /// <para>
    /// Await the task on a UI thread. Blocking that thread with <c>Wait()</c> or <c>Result</c> is a deadlock as soon as a subscriber continues on it.
    /// When the method is called on another thread, the updates of live translations and XAML that are posted to the UI thread are not waited for.
    /// </para>
    /// <para>
    /// With <see cref="SynchronizeUICulture"/>, an <c>async</c> method that calls this one has the new <see cref="CultureInfo.CurrentUICulture"/>, but its
    /// caller does not: .NET gives the caller its own back. Code that needs it afterwards on the UI thread calls this method in a method that is
    /// not <c>async</c> and passes the task on.
    /// </para>
    /// </remarks>
    /// <param name="culture">The culture.</param>
    /// <param name="cancellationToken">The token that is passed to the subscribers of <see cref="LocalizationInvalidated"/> and <see cref="LanguageChanged"/>.</param>
    /// <returns>A task that completes when all subscribers are done.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="culture"/> is <see langword="null"/>; thrown by the call itself.</exception>
    public Task SetCultureAsync(CultureInfo culture, CancellationToken cancellationToken = default)
    {
        if (culture is null)
        {
            throw new ArgumentNullException(nameof(culture));
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled(cancellationToken);
        }

        if (!this.TryChangeCulture(culture, out var version))
        {
            return Task.CompletedTask;
        }

        // This method is not async itself: CultureInfo.CurrentUICulture, set with SynchronizeUICulture, would never flow back to the caller.
        var errors = new AwaitingErrorCollector();
        this.RaiseCultureChanged(culture, version, errors, cancellationToken);
        return errors.CompleteAsync();
    }

    /// <summary>
    /// Gets the cultures of one domain, by the rules of <see cref="AvailableCultures"/>: for an application whose libraries have more languages than it
    /// has itself, with <c>Texts.Domain</c>.
    /// </summary>
    /// <remarks>
    /// Each call may return another instance. Call it again when <see cref="PropertyChanged"/> is raised for <see cref="AvailableCultures"/>, which is
    /// raised when the list of all domains changed and after that property was read. As for the first lookup of a domain, the module initializer
    /// of the assembly that the domain is named after is run when nothing is registered for the domain yet.
    /// </remarks>
    /// <param name="domain">The catalog domain.</param>
    /// <returns>The cultures, sorted by name; none when nothing is registered for the domain.</returns>
    public IReadOnlyList<CultureInfo> GetAvailableCultures(string domain)
    {
        CheckDomain(domain);
        var cultures = new CultureListBuilder();
        var failures = new List<CatalogLoadFailed>();
        ICatalogSource? source = null;
        this.catalogOverrides?.TryGetValue(domain, out source);
        CatalogRegistry.AddCultures(domain, cultures, source is null, failures);
        if (source != null)
        {
            this.AddOverrideCultures(domain, source, cultures, failures);
        }

        var list = cultures.Build();
        CatalogRegistry.RaiseLoadFailed(failures);
        return list;
    }

    /// <summary>
    /// Makes this manager <see cref="Current"/> for the calling async flow, and everything it starts, until the returned scope is disposed.
    /// </summary>
    /// <remarks>
    /// A scope set inside an async method does not flow back out of it. Disposing scopes out of order does not throw: a disposed scope is skipped.
    /// </remarks>
    /// <returns>The scope.</returns>
    public IDisposable Use()
    {
        var scope = new Scope(this, Ambient.Value);
        Ambient.Value = scope;
        return scope;
    }

    /// <summary>
    /// Translates a text (gettext).
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="text">The text (msgid).</param>
    /// <returns>The translation, or the text when there is none.</returns>
    public string GetString(string domain, string text)
    {
        CheckDomainAndText(domain, text);
        return this.Translate(this.State, domain, null, text);
    }

    /// <summary>
    /// Translates an interpolated text and formats it with <see cref="Culture"/> when it has arguments.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="text">The interpolated text; its named msgid (<see cref="LocalizeFormat.Id"/>) is looked up.</param>
    /// <returns>The translation.</returns>
    public string GetString(string domain, LocalizeFormat text)
    {
        CheckDomain(domain);
        return this.TranslateText(this.State, domain, null, in text);
    }

    /// <summary>
    /// Translates a marked text in the domain it was marked in.
    /// </summary>
    /// <param name="text">The marked text.</param>
    /// <returns>The translation.</returns>
    public string GetString(LocalizableText text)
    {
        CheckLocalizable(text);
        return this.Translate(this.State, text.Domain, text.Context, text.Id);
    }

    /// <summary>
    /// Translates a text in a context (pgettext).
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="context">The context (msgctxt).</param>
    /// <param name="text">The text (msgid).</param>
    /// <returns>The translation.</returns>
    public string GetParticularString(string domain, string context, string text)
    {
        CheckDomainAndText(domain, text);
        CheckContext(context);
        return this.Translate(this.State, domain, context, text);
    }

    /// <summary>
    /// Translates an interpolated text in a context and formats it with <see cref="Culture"/> when it has arguments.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="context">The context (msgctxt).</param>
    /// <param name="text">The interpolated text; its named msgid (<see cref="LocalizeFormat.Id"/>) is looked up.</param>
    /// <returns>The translation.</returns>
    public string GetParticularString(string domain, string context, LocalizeFormat text)
    {
        CheckDomain(domain);
        CheckContext(context);
        return this.TranslateText(this.State, domain, context, in text);
    }

    /// <summary>
    /// Translates a plural (ngettext) and formats it with <c>[count]</c>.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="text">The singular text (msgid).</param>
    /// <param name="pluralText">The plural text (msgid_plural).</param>
    /// <param name="count">The number that selects the form.</param>
    /// <returns>The translation.</returns>
    public string GetPluralString(string domain, string text, string pluralText, long count)
    {
        CheckPlural(domain, text, pluralText);
        return this.TranslatePluralFormat(this.State, domain, null, text, pluralText, count, ReadOnlySpan<object?>.Empty);
    }

    /// <summary>
    /// Translates an interpolated plural and formats it with the plural's arguments, or <c>[count]</c> when it has none.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="text">The interpolated singular text.</param>
    /// <param name="pluralText">The interpolated plural text; the arguments of both texts serve every form, those of the plural text first.</param>
    /// <param name="count">The number that selects the form.</param>
    /// <returns>The translation.</returns>
    public string GetPluralString(string domain, LocalizeFormat text, LocalizeFormat pluralText, long count)
    {
        CheckDomain(domain);
        return this.TranslatePluralText(this.State, domain, null, in text, in pluralText, count);
    }

    /// <summary>
    /// Translates a plural with a constant singular and an interpolated plural, formatted with the plural's arguments, or <c>[count]</c> when it has none.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="text">The singular text (msgid).</param>
    /// <param name="pluralText">The interpolated plural text; the arguments of both texts serve every form, those of the plural text first.</param>
    /// <param name="count">The number that selects the form.</param>
    /// <returns>The translation.</returns>
    public string GetPluralString(string domain, string text, LocalizeFormat pluralText, long count)
    {
        CheckDomainAndText(domain, text);
        var singular = LocalizeFormat.FromString(text);
        return this.TranslatePluralText(this.State, domain, null, in singular, in pluralText, count);
    }

    /// <summary>
    /// Translates a plural in a context (npgettext) and formats it with <c>[count]</c>.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="context">The context (msgctxt).</param>
    /// <param name="text">The singular text (msgid).</param>
    /// <param name="pluralText">The plural text (msgid_plural).</param>
    /// <param name="count">The number that selects the form.</param>
    /// <returns>The translation.</returns>
    public string GetParticularPluralString(string domain, string context, string text, string pluralText, long count)
    {
        CheckPlural(domain, text, pluralText);
        CheckContext(context);
        return this.TranslatePluralFormat(this.State, domain, context, text, pluralText, count, ReadOnlySpan<object?>.Empty);
    }

    /// <summary>
    /// Translates an interpolated plural in a context and formats it with the plural's arguments, or <c>[count]</c> when it has none.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="context">The context (msgctxt).</param>
    /// <param name="text">The interpolated singular text.</param>
    /// <param name="pluralText">The interpolated plural text; the arguments of both texts serve every form, those of the plural text first.</param>
    /// <param name="count">The number that selects the form.</param>
    /// <returns>The translation.</returns>
    public string GetParticularPluralString(string domain, string context, LocalizeFormat text, LocalizeFormat pluralText, long count)
    {
        CheckDomain(domain);
        CheckContext(context);
        return this.TranslatePluralText(this.State, domain, context, in text, in pluralText, count);
    }

    /// <summary>
    /// Translates a plural with a constant singular and an interpolated plural in a context, formatted with the plural's arguments, or
    /// <c>[count]</c> when it has none.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="context">The context (msgctxt).</param>
    /// <param name="text">The singular text (msgid).</param>
    /// <param name="pluralText">The interpolated plural text; the arguments of both texts serve every form, those of the plural text first.</param>
    /// <param name="count">The number that selects the form.</param>
    /// <returns>The translation.</returns>
    public string GetParticularPluralString(string domain, string context, string text, LocalizeFormat pluralText, long count)
    {
        CheckDomainAndText(domain, text);
        CheckContext(context);
        var singular = LocalizeFormat.FromString(text);
        return this.TranslatePluralText(this.State, domain, context, in singular, in pluralText, count);
    }

    /// <summary>
    /// Translates an enum value: the registered text of an enum marked with <see cref="LocalizedEnumAttribute"/>, or the member name.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="context">A context that overrides the registered one (the enum's type name), or <see langword="null"/>.</param>
    /// <returns>The translation.</returns>
    public string GetEnumString<TEnum>(TEnum value, string? context = null)
        where TEnum : struct, Enum
    {
        return this.GetEnumString(this.State, value, context);
    }

    /// <summary>
    /// Translates a boxed enum value: the registered text of an enum marked with <see cref="LocalizedEnumAttribute"/>, or the member name.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="context">A context that overrides the registered one (the enum's type name), or <see langword="null"/>.</param>
    /// <returns>The translation.</returns>
    public string GetEnumString(Enum value, string? context = null)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        return this.GetEnumString(this.State, value, context);
    }

    /// <summary>
    /// Gets the argument names of a msgid known only at run time, such as one written in XAML, in the order
    /// <see cref="GetFormattedString"/> and <see cref="GetFormattedPluralString"/> take the arguments: the names in order of first
    /// appearance, those of <paramref name="pluralText"/> first. For a numbered msgid (<c>{0} files</c>) they are the numbers from
    /// <c>0</c> up to the highest hole number; a msgid without holes, with malformed braces or with a numeric hole that is not at its own
    /// argument index has none.
    /// </summary>
    /// <remarks>Used by the XAML packages of Sundew.GetText; not meant to be called by hand.</remarks>
    /// <param name="text">The msgid.</param>
    /// <param name="pluralText">The msgid_plural, or <see langword="null"/>.</param>
    /// <returns>The argument names.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static IReadOnlyList<string> GetArgumentNames(string text, string? pluralText)
    {
        if (text is null)
        {
            throw new ArgumentNullException(nameof(text));
        }

        return NamedFormatCache.Get(text, pluralText).ReadOnlyNames;
    }

    /// <summary>
    /// Translates a composite format known only at run time and formats it with run-time arguments and <see cref="Culture"/>; registered
    /// enum arguments are translated. A translation that cannot be formatted falls back to the format, and nothing throws.
    /// </summary>
    /// <remarks>
    /// A named msgid (<c>{Done} of {Total} files</c>) takes one argument per name, in the order the names first appear. Its translations
    /// may reorder the names; each is converted once per catalog entry, names matched ordinally. The alignment and format written in the
    /// msgid (<c>{Price:N2}</c>) apply to every translation, whose own are dropped, and they are not part of the msgid the catalogs are
    /// searched for (<c>{Price} each</c> for <c>{Price:N2} each</c>), as in C#. A translation with an unknown name or broken braces
    /// falls back to the msgid. A numbered msgid (<c>{0} files</c>) and its translations are used as written.
    /// </remarks>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="context">The context (msgctxt), or <see langword="null"/>.</param>
    /// <param name="format">The composite format (msgid).</param>
    /// <param name="arguments">The arguments; with none, the text is not formatted.</param>
    /// <returns>The translation.</returns>
    public string GetFormattedString(string domain, string? context, string format, IReadOnlyList<object?> arguments)
    {
        CheckDomainAndText(domain, format, nameof(format));
        if (arguments is null)
        {
            throw new ArgumentNullException(nameof(arguments));
        }

        return this.TranslateFormat(this.State, domain, context, format, arguments);
    }

    /// <summary>
    /// Translates a plural known only at run time and formats it with run-time arguments, or <c>[count]</c> when there are none.
    /// </summary>
    /// <remarks>
    /// Named msgids work as in <see cref="GetFormattedString"/>; the arguments follow the names of <paramref name="pluralText"/> first, then
    /// those only <paramref name="text"/> has.
    /// </remarks>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="context">The context (msgctxt), or <see langword="null"/>.</param>
    /// <param name="text">The singular text (msgid).</param>
    /// <param name="pluralText">The plural text (msgid_plural).</param>
    /// <param name="count">The number that selects the form.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The translation.</returns>
    public string GetFormattedPluralString(string domain, string? context, string text, string pluralText, long count, IReadOnlyList<object?> arguments)
    {
        CheckPlural(domain, text, pluralText);
        if (arguments is null)
        {
            throw new ArgumentNullException(nameof(arguments));
        }

        return this.TranslatePluralFormat(this.State, domain, context, text, pluralText, count, arguments);
    }

    /// <summary>
    /// Gets a live translation of a text (gettext).
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="text">The text (msgid).</param>
    /// <returns>The live translation.</returns>
    public LocalizedText Text(string domain, string text)
    {
        CheckDomainAndText(domain, text);
        return new LocalizedText(this, domain, null, text, null, Array.Empty<object?>());
    }

    /// <summary>
    /// Gets a live translation of an interpolated text, formatted with <see cref="Culture"/> when it has arguments.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="text">The interpolated text; its named msgid (<see cref="LocalizeFormat.Id"/>) is looked up.</param>
    /// <returns>The live translation.</returns>
    public LocalizedText Text(string domain, LocalizeFormat text)
    {
        CheckDomain(domain);
        return CreateText(this, domain, null, in text);
    }

    /// <summary>
    /// Gets a live translation of a marked text, in the domain it was marked in.
    /// </summary>
    /// <param name="text">The marked text.</param>
    /// <returns>The live translation.</returns>
    public LocalizedText Text(LocalizableText text)
    {
        CheckLocalizable(text);
        return new LocalizedText(this, text.Domain, text.Context, text.Id, null, Array.Empty<object?>());
    }

    /// <summary>
    /// Gets a live translation of a text in a context (pgettext).
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="context">The context (msgctxt).</param>
    /// <param name="text">The text (msgid).</param>
    /// <returns>The live translation.</returns>
    public LocalizedText Particular(string domain, string context, string text)
    {
        CheckDomainAndText(domain, text);
        CheckContext(context);
        return new LocalizedText(this, domain, context, text, null, Array.Empty<object?>());
    }

    /// <summary>
    /// Gets a live translation of an interpolated text in a context.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="context">The context (msgctxt).</param>
    /// <param name="text">The interpolated text; its named msgid (<see cref="LocalizeFormat.Id"/>) is looked up.</param>
    /// <returns>The live translation.</returns>
    public LocalizedText Particular(string domain, string context, LocalizeFormat text)
    {
        CheckDomain(domain);
        CheckContext(context);
        return CreateText(this, domain, context, in text);
    }

    /// <summary>
    /// Gets a live plural translation (ngettext), formatted with <c>[Count]</c>.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="text">The singular text (msgid).</param>
    /// <param name="pluralText">The plural text (msgid_plural).</param>
    /// <param name="count">The number that selects the form.</param>
    /// <param name="countExpression">Filled in by the compiler and not used, since the arguments are <c>[Count]</c>; it keeps a call with an interpolated singular and a constant plural ambiguous (CS0121) instead of formatting the singular into the msgid. Leave it out: an argument written for it is reported as error SGT0011; a method of your own that takes the texts and the count may pass them on with its own <c>[CallerArgumentExpression]</c> parameter for the count.</param>
    /// <returns>The live translation.</returns>
    public LocalizedPlural Plural(string domain, string text, string pluralText, long count, [CallerArgumentExpression("count")] string? countExpression = null)
    {
        CheckPlural(domain, text, pluralText);
        return new LocalizedPlural(this, domain, null, text, pluralText, null, null, 0, null, count);
    }

    /// <summary>
    /// Gets a live plural translation of interpolated texts, formatted with the plural's arguments, or <c>[Count]</c> when it has none.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="text">The interpolated singular text.</param>
    /// <param name="pluralText">The interpolated plural text; the arguments of both texts serve every form, those of the plural text first.</param>
    /// <param name="count">The number that selects the form.</param>
    /// <param name="countExpression">The source text of the count argument, filled in by the compiler; the arguments written the same way are the ones <see cref="LocalizedPlural.Count"/> replaces. Leave it out: an argument written for it is reported as error SGT0011; a method of your own that takes the texts and the count may pass them on with its own <c>[CallerArgumentExpression]</c> parameter for the count.</param>
    /// <returns>The live translation.</returns>
    public LocalizedPlural Plural(string domain, LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression("count")] string? countExpression = null)
    {
        CheckDomain(domain);
        return CreatePlural(this, domain, null, in text, in pluralText, count, countExpression);
    }

    /// <summary>
    /// Gets a live plural translation of a constant singular and an interpolated plural, formatted with the plural's arguments, or
    /// <c>[Count]</c> when it has none.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="text">The singular text (msgid).</param>
    /// <param name="pluralText">The interpolated plural text; the arguments of both texts serve every form, those of the plural text first.</param>
    /// <param name="count">The number that selects the form.</param>
    /// <param name="countExpression">The source text of the count argument, filled in by the compiler; the arguments written the same way are the ones <see cref="LocalizedPlural.Count"/> replaces. Leave it out: an argument written for it is reported as error SGT0011; a method of your own that takes the texts and the count may pass them on with its own <c>[CallerArgumentExpression]</c> parameter for the count.</param>
    /// <returns>The live translation.</returns>
    public LocalizedPlural Plural(string domain, string text, LocalizeFormat pluralText, long count, [CallerArgumentExpression("count")] string? countExpression = null)
    {
        CheckDomainAndText(domain, text);
        var singular = LocalizeFormat.FromString(text);
        return CreatePlural(this, domain, null, in singular, in pluralText, count, countExpression);
    }

    /// <summary>
    /// Gets a live plural translation in a context (npgettext), formatted with <c>[Count]</c>.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="context">The context (msgctxt).</param>
    /// <param name="text">The singular text (msgid).</param>
    /// <param name="pluralText">The plural text (msgid_plural).</param>
    /// <param name="count">The number that selects the form.</param>
    /// <param name="countExpression">Filled in by the compiler and not used, since the arguments are <c>[Count]</c>; it keeps a call with an interpolated singular and a constant plural ambiguous (CS0121) instead of formatting the singular into the msgid. Leave it out: an argument written for it is reported as error SGT0011; a method of your own that takes the texts and the count may pass them on with its own <c>[CallerArgumentExpression]</c> parameter for the count.</param>
    /// <returns>The live translation.</returns>
    public LocalizedPlural ParticularPlural(string domain, string context, string text, string pluralText, long count, [CallerArgumentExpression("count")] string? countExpression = null)
    {
        CheckPlural(domain, text, pluralText);
        CheckContext(context);
        return new LocalizedPlural(this, domain, context, text, pluralText, null, null, 0, null, count);
    }

    /// <summary>
    /// Gets a live plural translation of interpolated texts in a context, formatted with the plural's arguments, or <c>[Count]</c> when it has none.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="context">The context (msgctxt).</param>
    /// <param name="text">The interpolated singular text.</param>
    /// <param name="pluralText">The interpolated plural text; the arguments of both texts serve every form, those of the plural text first.</param>
    /// <param name="count">The number that selects the form.</param>
    /// <param name="countExpression">The source text of the count argument, filled in by the compiler; the arguments written the same way are the ones <see cref="LocalizedPlural.Count"/> replaces. Leave it out: an argument written for it is reported as error SGT0011; a method of your own that takes the texts and the count may pass them on with its own <c>[CallerArgumentExpression]</c> parameter for the count.</param>
    /// <returns>The live translation.</returns>
    public LocalizedPlural ParticularPlural(string domain, string context, LocalizeFormat text, LocalizeFormat pluralText, long count, [CallerArgumentExpression("count")] string? countExpression = null)
    {
        CheckDomain(domain);
        CheckContext(context);
        return CreatePlural(this, domain, context, in text, in pluralText, count, countExpression);
    }

    /// <summary>
    /// Gets a live plural translation of a constant singular and an interpolated plural in a context, formatted with the plural's arguments,
    /// or <c>[Count]</c> when it has none.
    /// </summary>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="context">The context (msgctxt).</param>
    /// <param name="text">The singular text (msgid).</param>
    /// <param name="pluralText">The interpolated plural text; the arguments of both texts serve every form, those of the plural text first.</param>
    /// <param name="count">The number that selects the form.</param>
    /// <param name="countExpression">The source text of the count argument, filled in by the compiler; the arguments written the same way are the ones <see cref="LocalizedPlural.Count"/> replaces. Leave it out: an argument written for it is reported as error SGT0011; a method of your own that takes the texts and the count may pass them on with its own <c>[CallerArgumentExpression]</c> parameter for the count.</param>
    /// <returns>The live translation.</returns>
    public LocalizedPlural ParticularPlural(string domain, string context, string text, LocalizeFormat pluralText, long count, [CallerArgumentExpression("count")] string? countExpression = null)
    {
        CheckDomainAndText(domain, text);
        CheckContext(context);
        var singular = LocalizeFormat.FromString(text);
        return CreatePlural(this, domain, context, in singular, in pluralText, count, countExpression);
    }

    /// <summary>
    /// Gets a live translation of an interpolated format whose arguments can be set later through its indexer.
    /// </summary>
    /// <remarks>A <see cref="string"/> argument calls <see cref="Format(string, string)"/> instead.</remarks>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="format">The interpolated format; its named msgid (<see cref="LocalizeFormat.Id"/>) is looked up, and its distinct holes, in order of first appearance, are the initial arguments.</param>
    /// <returns>The live translation.</returns>
    public LocalizedFormat Format(string domain, LocalizeFormat format)
    {
        CheckDomain(domain);
        return CreateFormat(this, domain, null, in format);
    }

    /// <summary>
    /// Gets a live translation of a composite format, such as <c>Signed in as {0}</c>, with one argument for each placeholder index up to
    /// the highest; the arguments are <see langword="null"/> until they are set through its indexer.
    /// </summary>
    /// <remarks>A format that is not a valid composite format, or has no placeholders, has no arguments and is never formatted.</remarks>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="format">The composite format (msgid).</param>
    /// <returns>The live translation.</returns>
    public LocalizedFormat Format(string domain, string format)
    {
        CheckDomainAndText(domain, format, nameof(format));
        return new LocalizedFormat(this, domain, null, format, null, CreatePlaceholderArguments(format));
    }

    /// <summary>
    /// Gets a live translation of an interpolated format in a context whose arguments can be set later through its indexer.
    /// </summary>
    /// <remarks>A <see cref="string"/> argument calls <see cref="ParticularFormat(string, string, string)"/> instead.</remarks>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="context">The context (msgctxt).</param>
    /// <param name="format">The interpolated format; its named msgid (<see cref="LocalizeFormat.Id"/>) is looked up, and its distinct holes, in order of first appearance, are the initial arguments.</param>
    /// <returns>The live translation.</returns>
    public LocalizedFormat ParticularFormat(string domain, string context, LocalizeFormat format)
    {
        CheckDomain(domain);
        CheckContext(context);
        return CreateFormat(this, domain, context, in format);
    }

    /// <summary>
    /// Gets a live translation of a composite format in a context, with one argument for each placeholder index up to the highest; the
    /// arguments are <see langword="null"/> until they are set through its indexer.
    /// </summary>
    /// <remarks>A format that is not a valid composite format, or has no placeholders, has no arguments and is never formatted.</remarks>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="context">The context (msgctxt).</param>
    /// <param name="format">The composite format (msgid).</param>
    /// <returns>The live translation.</returns>
    public LocalizedFormat ParticularFormat(string domain, string context, string format)
    {
        CheckDomainAndText(domain, format, nameof(format));
        CheckContext(context);
        return new LocalizedFormat(this, domain, context, format, null, CreatePlaceholderArguments(format));
    }

    /// <summary>
    /// Gets a live translation of a composite format known only at run time, such as <c>Signed in as {0}</c>, with the given number of
    /// arguments, which are <see langword="null"/> until they are set through its indexer.
    /// </summary>
    /// <remarks>
    /// For a library that counted the arguments itself; not meant to be called by hand: <see cref="Format(string, string)"/> and
    /// <see cref="ParticularFormat(string, string, string)"/> count them from the format.
    /// </remarks>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="context">The context (msgctxt), or <see langword="null"/>.</param>
    /// <param name="format">The composite format (msgid).</param>
    /// <param name="argumentCount">The number of arguments.</param>
    /// <returns>The live translation.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public LocalizedFormat Format(string domain, string? context, string format, int argumentCount)
    {
        CheckDomainAndText(domain, format, nameof(format));
        if (argumentCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(argumentCount), argumentCount, "The number of arguments must not be negative.");
        }

        return new LocalizedFormat(this, domain, context, format, null, argumentCount == 0 ? Array.Empty<object?>() : new object?[argumentCount]);
    }

    /// <summary>
    /// Gets a live translation of an enum value whose <see cref="LocalizedEnum{TEnum}.Member"/> can be set later.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="context">A context that overrides the registered one (the enum's type name), or <see langword="null"/>.</param>
    /// <returns>The live translation.</returns>
    public LocalizedEnum<TEnum> EnumText<TEnum>(TEnum value, string? context = null)
        where TEnum : struct, Enum
    {
        return new LocalizedEnum<TEnum>(this, value, context);
    }

    /// <summary>
    /// Returns a description for diagnostics, such as <c>LocalizationManager(da-DK)</c>.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"LocalizationManager({this.Culture.Name})";
    }

    /// <summary>
    /// Raises <see cref="LocalizationInvalidated"/> with the unchanged culture after a registration changed a domain that has been looked
    /// up, unless this manager's catalog overrides cover the domain. Exceptions of listeners are only traced: registrations run in module
    /// initializers and must not fail for a listener's fault.
    /// </summary>
    /// <param name="domain">The domain whose registrations changed.</param>
    internal void InvalidateCatalogs(string domain)
    {
        if (this.catalogOverrides != null && this.catalogOverrides.ContainsKey(domain))
        {
            return;
        }

        var errors = new ErrorCollector();
        this.RaiseLocalizationInvalidated(new LocalizationInvalidated(this, this.State.Culture, LocalizationInvalidationReason.CatalogsChanged, Array.AsReadOnly(new[] { domain }), errors), errors, CancellationToken.None);
    }

    /// <summary>
    /// Raises <see cref="PropertyChanged"/> for <see cref="CatalogMode"/> and <see cref="AvailableCultures"/>, each if it was read before and is
    /// different now. Exceptions of listeners are only traced, as in <see cref="InvalidateCatalogs"/>.
    /// </summary>
    internal void NotifyCatalogProperties()
    {
        if (this.catalogMode.Update())
        {
            this.RaisePropertyChanged(CatalogModeChangedEventArgs, new ErrorCollector());
        }

        if (this.availableCultures.Update())
        {
            this.RaisePropertyChanged(AvailableCulturesChangedEventArgs, new ErrorCollector());
        }
    }

    /// <summary>
    /// Translates a text in the specified language: the first non-empty translation along the culture fallback chain, else the text.
    /// </summary>
    internal string Translate(LanguageState state, string domain, string? context, string text)
    {
        return this.FindTranslation(state, domain, context, text) ?? text;
    }

    /// <summary>
    /// Finds the translation of a text in the specified language: the first non-empty translation along the culture fallback chain.
    /// </summary>
    /// <returns>The translation, or <see langword="null"/> when there is none.</returns>
    internal string? FindTranslation(LanguageState state, string domain, string? context, string text)
    {
        if (text.Length == 0)
        {
            return null;
        }

        var key = context is null ? text : context + Catalog.CONTEXTGLUE + text;
        foreach (var cultureName in state.Names)
        {
            var catalogs = this.GetCatalogs(domain, cultureName);
            if (catalogs is null)
            {
                return null;
            }

            foreach (var catalog in catalogs.Catalogs)
            {
                if (catalog.Translations.TryGetValue(key, out var translations) && translations.Length > 0 && !string.IsNullOrEmpty(translations[0]))
                {
                    return translations[0];
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Translates a plural in the specified language: the form the catalog's plural rule selects along the culture fallback chain, else
    /// the singular for one and the plural otherwise.
    /// </summary>
    internal string TranslatePlural(LanguageState state, string domain, string? context, string text, string pluralText, long count)
    {
        return this.FindPluralTranslation(state, domain, context, text, count) ?? (count == 1 ? text : pluralText);
    }

    /// <summary>
    /// Finds the plural form of a translation in the specified language: the form the catalog's plural rule selects along the culture
    /// fallback chain.
    /// </summary>
    /// <returns>The form, or <see langword="null"/> when there is none.</returns>
    internal string? FindPluralTranslation(LanguageState state, string domain, string? context, string text, long count)
    {
        if (text.Length == 0)
        {
            return null;
        }

        var key = context is null ? text : context + Catalog.CONTEXTGLUE + text;
        foreach (var cultureName in state.Names)
        {
            var catalogs = this.GetCatalogs(domain, cultureName);
            if (catalogs is null)
            {
                return null;
            }

            foreach (var catalog in catalogs.Catalogs)
            {
                if (!catalog.Translations.TryGetValue(key, out var translations))
                {
                    continue;
                }

                var index = catalog.PluralRule.Evaluate(count);
                if (index >= 0 && index < translations.Length && !string.IsNullOrEmpty(translations[index]))
                {
                    return translations[index];
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Translates a text of the C# shorthand by its shape and formats it with its arguments; never throws. The translation is converted to an
    /// indexed format by <see cref="MessageShape.ConvertTranslation(string)"/>, and the indexed format of the msgid shows it untranslated.
    /// </summary>
    /// <param name="state">The language.</param>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="context">The context, or <see langword="null"/>.</param>
    /// <param name="shape">The shape.</param>
    /// <param name="arguments">The arguments, from index 0.</param>
    /// <returns>The translation.</returns>
    internal string TranslateShaped(LanguageState state, string domain, string? context, MessageShape shape, object?[] arguments)
    {
        var msgIdShape = shape.Shape;
        var translation = this.FindTranslation(state, domain, context, msgIdShape.MsgId);
        var fallback = msgIdShape.IndexedFormat;
        if (shape.ArgumentCount == 0)
        {
            // The msgid of an interpolated text doubles its literal braces, as a composite format does, so it is formatted even without
            // arguments: $"{{x}}" shows {x}, as the plural forms of a text without holes do.
            return SafeFormat.Format(state.Culture, translation ?? fallback, fallback, Array.Empty<object?>());
        }

        var format = translation is null ? fallback : shape.ConvertTranslation(translation) ?? fallback;
        return this.FormatIndexed(state, format, fallback, arguments, shape.ArgumentCount);
    }

    /// <summary>
    /// Translates a plural of the C# shorthand by its shape and formats the form with its arguments; never throws.
    /// </summary>
    /// <param name="state">The language.</param>
    /// <param name="domain">The catalog domain.</param>
    /// <param name="context">The context, or <see langword="null"/>.</param>
    /// <param name="shape">The shape, which has arguments.</param>
    /// <param name="count">The number that selects the form.</param>
    /// <param name="arguments">The arguments, from index 0.</param>
    /// <returns>The translation.</returns>
    internal string TranslatePluralShaped(LanguageState state, string domain, string? context, MessageShape shape, long count, object?[] arguments)
    {
        var msgIdShape = shape.Shape;
        var translation = this.FindPluralTranslation(state, domain, context, msgIdShape.MsgId, count);
        var fallback = count == 1 ? msgIdShape.IndexedFormat : msgIdShape.PluralIndexedFormat!;
        var format = translation is null ? fallback : shape.ConvertTranslation(translation) ?? fallback;
        return this.FormatIndexed(state, format, fallback, arguments, shape.ArgumentCount);
    }

    /// <summary>
    /// Formats an indexed format with the first <paramref name="argumentCount"/> arguments and the language's culture, translating registered
    /// enum arguments; never throws. The arguments are copied only when an enum is translated.
    /// </summary>
    internal string FormatIndexed(LanguageState state, string format, string fallback, object?[] arguments, int argumentCount)
    {
        object?[]? prepared = null;
        for (var i = 0; i < argumentCount; i++)
        {
            if (arguments[i] is Enum value && EnumTexts.TryGet(value, out var text))
            {
                if (prepared is null)
                {
                    prepared = new object?[argumentCount];
                    Array.Copy(arguments, prepared, argumentCount);
                }

                prepared[i] = this.Translate(state, text.Domain, text.Context, text.Id);
            }
        }

        return SafeFormat.Format(state.Culture, format, fallback, prepared ?? arguments, argumentCount);
    }

    /// <summary>
    /// Formats a translation with the arguments and the language's culture, translating registered enum arguments; never throws.
    /// </summary>
    internal string FormatTranslation(LanguageState state, string translation, string fallback, IReadOnlyList<object?> arguments)
    {
        var prepared = new object?[arguments.Count];
        for (var i = 0; i < prepared.Length; i++)
        {
            prepared[i] = this.PrepareArgument(state, arguments[i]);
        }

        return SafeFormat.Format(state.Culture, translation, fallback, prepared);
    }

    /// <summary>
    /// Formats a translation with the arguments of an interpolated text, without boxing them in a list first; never throws.
    /// </summary>
    internal string FormatTranslation(LanguageState state, string translation, string fallback, ReadOnlySpan<object?> arguments)
    {
        var prepared = new object?[arguments.Length];
        for (var i = 0; i < prepared.Length; i++)
        {
            prepared[i] = this.PrepareArgument(state, arguments[i]);
        }

        return SafeFormat.Format(state.Culture, translation, fallback, prepared);
    }

    internal string GetEnumString<TEnum>(LanguageState state, TEnum value, string? context)
        where TEnum : struct, Enum
    {
        return EnumTexts.TryGet(value, out var text) ? this.Translate(state, text.Domain, context ?? text.Context, text.Id) : value.ToString();
    }

    internal string GetEnumString(LanguageState state, Enum value, string? context)
    {
        return EnumTexts.TryGet(value, out var text) ? this.Translate(state, text.Domain, context ?? text.Context, text.Id) : value.ToString();
    }

    private static LocalizedText CreateText(LocalizationManager manager, string domain, string? context, in LocalizeFormat text)
    {
        var shape = text.GetShape();
        return shape is null
            ? new LocalizedText(manager, domain, context, text.PlainText!, null, Array.Empty<object?>())
            : new LocalizedText(manager, domain, context, shape.Shape.MsgId, shape, shape.GetArguments(text.Values, true));
    }

    private static LocalizedFormat CreateFormat(LocalizationManager manager, string domain, string? context, in LocalizeFormat format)
    {
        var shape = format.GetShape();
        if (shape is null)
        {
            var plain = format.PlainText!;
            return new LocalizedFormat(manager, domain, context, plain, null, CreatePlaceholderArguments(plain));
        }

        return new LocalizedFormat(manager, domain, context, shape.Shape.MsgId, shape, shape.GetArguments(format.Values, false));
    }

    private static LocalizedPlural CreatePlural(LocalizationManager manager, string domain, string? context, in LocalizeFormat text, in LocalizeFormat pluralText, long count, string? countExpression)
    {
        var shape = pluralText.Slots is null ? null : MessageShapeCache.GetPlural(in pluralText, in text);
        if (shape is null || shape.ArgumentCount == 0)
        {
            return new LocalizedPlural(manager, domain, context, shape?.Shape.MsgId ?? text.Id, shape?.Shape.PluralMsgId ?? pluralText.Id, null, null, 0, null, count);
        }

        var arguments = shape.GetPluralArguments(pluralText.Values, text.PlainText is null ? text.Values : null);
        return new LocalizedPlural(manager, domain, context, shape.Shape.MsgId, shape.Shape.PluralMsgId!, shape, arguments, shape.FindCountArguments(countExpression), countExpression, count);
    }

    private static void CheckDomain(string domain)
    {
        if (domain is null)
        {
            throw new ArgumentNullException(nameof(domain));
        }
    }

    private static object?[] CreatePlaceholderArguments(string format)
    {
        return FormatPlaceholders.TryGetHighestIndex(format, out var highestIndex) && highestIndex >= 0 ? new object?[highestIndex + 1] : Array.Empty<object?>();
    }

    private static void CheckContext(string context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }
    }

    private static void CheckDomainAndText(string domain, string text, string textName = "text")
    {
        CheckDomain(domain);
        if (text is null)
        {
            throw new ArgumentNullException(textName);
        }
    }

    private static void CheckPlural(string domain, string text, string pluralText)
    {
        CheckDomainAndText(domain, text);
        if (pluralText is null)
        {
            throw new ArgumentNullException(nameof(pluralText));
        }
    }

    private static void CheckLocalizable(LocalizableText text)
    {
        if (text.Domain is null || text.Id is null)
        {
            throw new ArgumentException("The marked text has no domain or no text.", nameof(text));
        }
    }

    private string TranslateFormat(LanguageState state, string domain, string? context, string format, IReadOnlyList<object?> arguments)
    {
        if (arguments.Count != 0)
        {
            var named = NamedFormatCache.Get(format, null);
            if (named.Layout == NamedLayout.Named)
            {
                var found = this.FindTranslation(state, domain, context, named.LookupMsgId);
                var indexed = found is null ? named.IndexedFormat : named.ConvertTranslation(found) ?? named.IndexedFormat;
                return this.FormatTranslation(state, indexed, named.IndexedFormat, arguments);
            }
        }

        var translation = this.Translate(state, domain, context, format);
        return arguments.Count == 0 ? translation : this.FormatTranslation(state, translation, format, arguments);
    }

    private string TranslateText(LanguageState state, string domain, string? context, in LocalizeFormat text)
    {
        var shape = text.GetShape();
        return shape is null ? this.Translate(state, domain, context, text.PlainText!) : this.TranslateShaped(state, domain, context, shape, shape.GetArguments(text.Values, true));
    }

    private string TranslatePluralText(LanguageState state, string domain, string? context, in LocalizeFormat text, in LocalizeFormat pluralText, long count)
    {
        var shape = pluralText.Slots is null ? null : MessageShapeCache.GetPlural(in pluralText, in text);
        if (shape is null || shape.ArgumentCount == 0)
        {
            return this.TranslatePluralFormat(state, domain, context, shape?.Shape.MsgId ?? text.Id, shape?.Shape.PluralMsgId ?? pluralText.Id, count, ReadOnlySpan<object?>.Empty);
        }

        var arguments = shape.GetPluralArguments(pluralText.Values, text.PlainText is null ? text.Values : null);
        return this.TranslatePluralShaped(state, domain, context, shape, count, arguments);
    }

    private string TranslatePluralFormat(LanguageState state, string domain, string? context, string text, string pluralText, long count, IReadOnlyList<object?> arguments)
    {
        if (arguments.Count != 0)
        {
            var named = NamedFormatCache.Get(text, pluralText);
            if (named.Layout == NamedLayout.Named)
            {
                var found = this.FindPluralTranslation(state, domain, context, named.LookupMsgId, count);
                var fallback = count == 1 ? named.IndexedFormat : named.PluralIndexedFormat!;
                var indexed = found is null ? fallback : named.ConvertTranslation(found) ?? fallback;
                return this.FormatTranslation(state, indexed, fallback, arguments);
            }
        }

        var translation = this.TranslatePlural(state, domain, context, text, pluralText, count);
        return this.FormatTranslation(state, translation, count == 1 ? text : pluralText, arguments.Count == 0 ? new object?[] { count } : arguments);
    }

    private string TranslatePluralFormat(LanguageState state, string domain, string? context, string text, string pluralText, long count, ReadOnlySpan<object?> arguments)
    {
        var translation = this.TranslatePlural(state, domain, context, text, pluralText, count);
        var fallback = count == 1 ? text : pluralText;
        return arguments.Length == 0
            ? this.FormatTranslation(state, translation, fallback, new object?[] { count })
            : this.FormatTranslation(state, translation, fallback, arguments);
    }

    private object? PrepareArgument(LanguageState state, object? argument)
    {
        return argument is Enum value && EnumTexts.TryGet(value, out var text) ? this.Translate(state, text.Domain, text.Context, text.Id) : argument;
    }

    /// <summary>
    /// Replaces the culture, unless the manager has it already, without telling anyone.
    /// </summary>
    private bool TryChangeCulture(CultureInfo culture, out int version)
    {
        lock (this.gate)
        {
            var current = this.state;
            version = current.Version;
            if (ReferenceEquals(current.Culture, culture))
            {
                return false;
            }

            version++;
            Volatile.Write(ref this.state, new LanguageState(culture, version));
        }

        if (this.SynchronizeUICulture)
        {
            CultureInfo.CurrentUICulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
        }

        return true;
    }

    /// <summary>
    /// Raises the events of a culture change on the calling thread. What the subscribers throw goes to the errors, which also decide whether
    /// subscribers that continue asynchronously are awaited.
    /// </summary>
    private void RaiseCultureChanged(CultureInfo culture, int version, ErrorCollector errors, CancellationToken cancellationToken)
    {
        this.RaiseLocalizationInvalidated(new LocalizationInvalidated(this, culture, LocalizationInvalidationReason.CultureChanged, Array.Empty<string>(), errors), errors, cancellationToken);

        // A listener that changed the culture again has delivered the newer change completely; announcing this one afterwards would
        // leave LanguageChanged subscribers with a culture that is no longer the manager's.
        if (this.State.Version == version)
        {
            try
            {
                // Each subscriber is wrapped by IsolatedNotify and adds its own exception to the errors, so every subscriber runs.
                this.languageChanged.Raise(new LanguageChanged(this, culture, errors), default, cancellationToken);
            }
            catch (Exception exception)
            {
                errors.Add(exception);
            }
        }

        if (this.State.Version == version)
        {
            this.RaisePropertyChanged(CultureChangedEventArgs, errors);
        }
    }

    /// <summary>
    /// Raises <see cref="LocalizationInvalidated"/>: the live translations first, then the public subscribers, each isolated.
    /// </summary>
    private void RaiseLocalizationInvalidated(LocalizationInvalidated invalidated, ErrorCollector errors, CancellationToken cancellationToken)
    {
        try
        {
            this.liveValues.Raise(invalidated);
        }
        catch (Exception exception)
        {
            errors.Add(exception);
        }

        try
        {
            this.localizationInvalidated.Raise(invalidated, default, cancellationToken);
        }
        catch (Exception exception)
        {
            errors.Add(exception);
        }
    }

    /// <summary>
    /// Raises <see cref="PropertyChanged"/>, each handler on its own, so that one that throws does not stop the others.
    /// </summary>
    private void RaisePropertyChanged(PropertyChangedEventArgs arguments, ErrorCollector errors)
    {
        var handlers = this.PropertyChanged;
        if (handlers is null)
        {
            return;
        }

        foreach (var handler in handlers.GetInvocationList())
        {
            try
            {
                ((PropertyChangedEventHandler)handler).Invoke(this, arguments);
            }
            catch (Exception exception)
            {
                errors.Add(exception);
            }
        }
    }

    private CatalogMode ComputeCatalogMode(List<CatalogLoadFailed> failures)
    {
        var registeredMode = CatalogRegistry.GetMode();
        if (this.catalogOverrides is null)
        {
            return registeredMode;
        }

        // Found once per manager, as its catalogs are loaded once.
        var mode = Volatile.Read(ref this.overrideMode);
        if (mode == UnknownMode)
        {
            mode = (int)CatalogMode.Compiled;
            foreach (var pair in this.catalogOverrides)
            {
                mode = Math.Max(mode, (int)Registration.GetMode(pair.Value, pair.Key));
            }

            Volatile.Write(ref this.overrideMode, mode);
        }

        return (CatalogMode)Math.Max(mode, (int)registeredMode);
    }

    private IReadOnlyList<CultureInfo> ComputeAvailableCultures(List<CatalogLoadFailed> failures)
    {
        var cultures = new CultureListBuilder();
        CatalogRegistry.AddCultures(cultures, this.catalogOverrides, failures);
        if (this.catalogOverrides != null)
        {
            foreach (var pair in this.catalogOverrides)
            {
                this.AddOverrideCultures(pair.Key, pair.Value, cultures, failures);
            }
        }

        return cultures.Build();
    }

    private void AddOverrideCultures(string domain, ICatalogSource source, CultureListBuilder cultures, List<CatalogLoadFailed> failures)
    {
        cultures.AddSourceLanguage((source as EmbeddedCatalogSource)?.GetSourceLanguage());
        cultures.AddCatalogs(this.overrideCultureNames!.GetOrAdd(
            domain,
            static (key, state) => CatalogRegistry.GetCultureNames(state.Source, key, () => state.Source.GetCultureNames(key), state.Failures),
            (Source: source, Failures: failures)));
    }

    private CatalogSet? GetCatalogs(string domain, string cultureName)
    {
        if (this.catalogOverrides != null && this.catalogOverrides.TryGetValue(domain, out var source))
        {
            var key = (domain, cultureName);
            if (this.overrideCatalogs!.TryGetValue(key, out var cached))
            {
                return cached;
            }

            // Raised once the result is cached, also what the source raises itself: a subscriber that translates would otherwise load it again.
            CatalogRegistry.DeferLoadFailed();
            try
            {
                var failures = new List<CatalogLoadFailed>();
                var catalogs = this.overrideCatalogs.GetOrAdd(
                    key,
                    static (key, state) =>
                    {
                        var catalog = CatalogRegistry.TryLoad(state.Source, key.Domain, key.CultureName, state.Failures);
                        return catalog is null ? CatalogSet.Empty : new CatalogSet(new[] { catalog });
                    },
                    (Source: source, Failures: failures));
                CatalogRegistry.RaiseLoadFailed(failures);
                return catalogs;
            }
            finally
            {
                CatalogRegistry.EndDeferLoadFailed();
            }
        }

        return CatalogRegistry.GetCatalogs(domain, cultureName);
    }

    /// <summary>
    /// A <see cref="Use"/> scope: one link of the chain of scopes of an async flow.
    /// </summary>
    private sealed class Scope : IDisposable
    {
        private int closed;

        public Scope(LocalizationManager manager, Scope? parent)
        {
            this.Manager = manager;
            this.Parent = parent;
        }

        public LocalizationManager Manager { get; }

        public Scope? Parent { get; }

        public bool IsClosed => Volatile.Read(ref this.closed) != 0;

        public static Scope? FirstOpen(Scope? scope)
        {
            while (scope != null && scope.IsClosed)
            {
                scope = scope.Parent;
            }

            return scope;
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref this.closed, 1) != 0)
            {
                return;
            }

            if (ReferenceEquals(Ambient.Value, this))
            {
                Ambient.Value = FirstOpen(this.Parent);
            }
        }
    }
}
