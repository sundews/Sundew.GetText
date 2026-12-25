// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveArgumentFollower.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Sundew.Base.Notifications;

/// <summary>
/// Makes a live translation follow the live texts among its arguments while something listens to it, and those among their arguments, at any
/// depth: when one of them changes the text, the translation announces it.
/// </summary>
/// <remarks>
/// <para>
/// Reading the text needs no notice: <see cref="LiveValue.Value"/> compares the live texts it was formatted with on every read. This class
/// only decides when the listeners are told. The translation subscribes to every live text below it itself, rather than each live text to
/// its own arguments, so an argument does not start to listen, texts that have each other as arguments are visited once, and no lock is held
/// from one text to the next. The subscriptions are weak like the one to the manager: an argument does not keep the translation alive.
/// </para>
/// <para>
/// A changed input of a live text (an argument, a count, an enum member) is announced on the thread that changed it. A language change is
/// announced on the notice of the translation's own manager, on its synchronization context: the live texts of the same manager are read
/// then, and none of them announces the language itself, so the order in which the manager tells them does not matter. Live texts of another
/// manager change with that one, so the translation listens to it as well. Listeners are not told again of a text they were told of, except
/// by the first change after a listener was added: what that one has read is not known.
/// </para>
/// </remarks>
internal sealed class LiveArgumentFollower
{
    // How often an announcement is made again because of newer ones that a listener makes itself while it is told: it may make one each time.
    private const int MaximumNested = 4;

    private readonly LiveValue target;
    private readonly ILiveValueOwner owner;
    private readonly LocalizationManager manager;
    private readonly Func<LiveArgumentChange, Subscription, CancellationToken, ValueTask> argumentChangedHandler;
    private readonly Func<LocalizationInvalidated, Subscription, CancellationToken, ValueTask> localizationInvalidatedHandler;

    // Guards what is followed. The lock of a live value may be taken inside it, but never the other way around.
    private readonly object followGate = new object();
    private readonly Dictionary<object, Link> links = new Dictionary<object, Link>();
    private int visit;
    private bool isFollowing;

    // Guards what was announced. Nothing else is locked inside it.
    private readonly object announceGate = new object();
    private string? announcedText;
    private int announcedLanguageVersion;
    private int announcedCatalogVersion;
    private bool isLocalizationAnnounced;
    private int announcement;
    private int announcingThreadId;

    /// <summary>
    /// Initializes a new instance of the <see cref="LiveArgumentFollower"/> class.
    /// </summary>
    /// <param name="target">The value of the live translation.</param>
    /// <param name="owner">The live translation.</param>
    /// <param name="manager">The manager of the live translation.</param>
    public LiveArgumentFollower(LiveValue target, ILiveValueOwner owner, LocalizationManager manager)
    {
        this.target = target;
        this.owner = owner;
        this.manager = manager;
        this.argumentChangedHandler = this.OnArgumentChanged;
        this.localizationInvalidatedHandler = this.OnLocalizationInvalidated;
    }

    /// <summary>
    /// Starts to follow after a listener was added.
    /// </summary>
    public void OnListenerAdded()
    {
        this.Update(false);

        // What the new listener has read is not known, so the next change is announced to it whatever the text.
        lock (this.announceGate)
        {
            this.announcedText = null;
            this.isLocalizationAnnounced = false;
        }
    }

    /// <summary>
    /// Stops following when the last listener was removed.
    /// </summary>
    public void OnListenerRemoved()
    {
        this.Update(false);
    }

    /// <summary>
    /// Follows the current live texts after one of the translation's own arguments was set or replaced by one.
    /// </summary>
    public void OnArgumentsReplaced()
    {
        this.Update(true);
    }

    /// <summary>
    /// Gets the text for an announcement that the translation makes itself, because one of its own inputs was set.
    /// </summary>
    /// <param name="number">The number of the announcement, for <see cref="PushIfSuperseded"/>.</param>
    /// <returns>The text.</returns>
    public string BeginAnnouncement(out int number)
    {
        var nested = 0;
        while (true)
        {
            var before = this.GetAnnouncement();
            var text = this.target.Value;
            lock (this.announceGate)
            {
                if (this.IsSuperseded(before, ref nested))
                {
                    continue;
                }

                number = this.Announce(text);
                return text;
            }
        }
    }

    /// <summary>
    /// Announces the text after the translation's own manager, or that of a live text below it, changed its language or a catalog. For its
    /// own manager the text is announced even when it is the same, but not when another manager announced the same change already.
    /// </summary>
    /// <param name="isOwnManager">Whether it is the manager of the translation.</param>
    /// <param name="errors">Collects the exceptions of the listeners, or <see langword="null"/> to let them out.</param>
    public void AnnounceLocalization(bool isOwnManager, ErrorCollector? errors)
    {
        string text;
        int number;
        var nested = 0;
        while (true)
        {
            var before = this.GetAnnouncement();
            var languageVersion = this.manager.State.Version;
            var catalogVersion = CatalogRegistry.Version;
            text = this.target.Value;
            lock (this.announceGate)
            {
                if (this.IsSuperseded(before, ref nested))
                {
                    continue;
                }

                var isAnnounced = string.Equals(this.announcedText, text, StringComparison.Ordinal);
                if (isAnnounced && (!isOwnManager || (this.isLocalizationAnnounced && this.announcedLanguageVersion == languageVersion && this.announcedCatalogVersion == catalogVersion)))
                {
                    return;
                }

                this.announcedLanguageVersion = languageVersion;
                this.announcedCatalogVersion = catalogVersion;
                this.isLocalizationAnnounced = true;
                number = this.Announce(text);
                break;
            }
        }

        this.target.Notify(text, errors);
        this.PushIfSuperseded(number, text, errors);
    }

    /// <summary>
    /// Pushes the current text to the observers again when a newer one was announced while an older one was pushed, by another thread or by a
    /// listener: the older one may have reached an observer last. Whoever listens to the event reads the current text anyway.
    /// </summary>
    /// <param name="number">The number of the announcement that was delivered.</param>
    /// <param name="text">The text that was delivered.</param>
    /// <param name="errors">Collects the exceptions of the observers, or <see langword="null"/> to let them out.</param>
    public void PushIfSuperseded(int number, string text, ErrorCollector? errors)
    {
        var nested = 0;
        while (this.target.HasObservers)
        {
            lock (this.announceGate)
            {
                if (!this.IsSuperseded(number, ref nested))
                {
                    return;
                }

                number = this.announcement;
            }

            var current = this.target.Value;
            if (string.Equals(current, text, StringComparison.Ordinal))
            {
                return;
            }

            text = current;
            this.target.Push(text, errors);
        }
    }

    /// <summary>
    /// Announces the text after a live text below the translation changed, unless it is the one last announced.
    /// </summary>
    private void AnnounceText()
    {
        string text;
        int number;
        var nested = 0;
        while (true)
        {
            var before = this.GetAnnouncement();
            text = this.target.Value;
            lock (this.announceGate)
            {
                if (this.IsSuperseded(before, ref nested))
                {
                    continue;
                }

                if (string.Equals(this.announcedText, text, StringComparison.Ordinal))
                {
                    return;
                }

                number = this.Announce(text);
                break;
            }
        }

        this.target.Notify(text, null);
        this.PushIfSuperseded(number, text, null);
    }

    /// <summary>
    /// Remembers a text as the one announced last. Called under the lock.
    /// </summary>
    /// <returns>The number of the announcement.</returns>
    private int Announce(string text)
    {
        this.announcedText = text;
        this.announcingThreadId = Environment.CurrentManagedThreadId;
        return ++this.announcement;
    }

    /// <summary>
    /// Determines whether a newer text was announced and has to be taken into account. Called under the lock.
    /// </summary>
    /// <param name="number">The number of the announcement it would be newer than.</param>
    /// <param name="nested">The number of newer ones this thread made, by application code that this class called: such code may make one every time, so only a few are followed.</param>
    /// <returns><see langword="true"/> if it was.</returns>
    private bool IsSuperseded(int number, ref int nested)
    {
        return this.announcement != number && (this.announcingThreadId != Environment.CurrentManagedThreadId || nested++ < MaximumNested);
    }

    /// <summary>
    /// Gets the number of the last announcement. Another number after the text was read means that another thread announced one meanwhile,
    /// which may be newer than the text read, so the text is read again: the text announced last is the current one.
    /// </summary>
    private int GetAnnouncement()
    {
        lock (this.announceGate)
        {
            return this.announcement;
        }
    }

    private ValueTask OnArgumentChanged(LiveArgumentChange change, Subscription subscription, CancellationToken cancellationToken)
    {
        // The handler never lets an exception out, because the event stops at the first handler that throws.
        change.Deliveries++;
        try
        {
            if (change.AreArgumentsReplaced)
            {
                this.Update(true);
            }

            if (change.IsForeign && this.IsLocalizationPending())
            {
                this.AnnounceOtherLocalization(null);
            }
            else
            {
                this.AnnounceText();
            }
        }
        catch (Exception exception)
        {
            change.Errors.Add(exception);
        }

        return default;
    }

    private ValueTask OnLocalizationInvalidated(LocalizationInvalidated invalidated, Subscription subscription, CancellationToken cancellationToken)
    {
        try
        {
            this.AnnounceOtherLocalization(invalidated.Errors);
        }
        catch (Exception exception)
        {
            LiveValue.Report(invalidated, exception);
        }

        return default;
    }

    private void AnnounceOtherLocalization(ErrorCollector? errors)
    {
        if (this.target.IsOnContext(out var context))
        {
            this.AnnounceLocalization(false, errors);
        }
        else
        {
            context.Post(static state => ((LiveArgumentFollower)state!).AnnounceLocalization(false, null), this);
        }
    }

    /// <summary>
    /// Determines whether the language or a catalog changed since such a change was last announced: it may be why a live text of the
    /// application changed, and it belongs on the synchronization context.
    /// </summary>
    private bool IsLocalizationPending()
    {
        lock (this.announceGate)
        {
            return this.announcedLanguageVersion != this.manager.State.Version || this.announcedCatalogVersion != CatalogRegistry.Version;
        }
    }

    private void Update(bool areArgumentsReplaced)
    {
        List<ForeignLiveText>? foreignTexts = null;
        lock (this.followGate)
        {
            var isListening = this.target.IsListening;
            if (isListening && !this.isFollowing)
            {
                lock (this.announceGate)
                {
                    this.announcedLanguageVersion = this.manager.State.Version;
                    this.announcedCatalogVersion = CatalogRegistry.Version;
                }
            }

            if (isListening != this.isFollowing || (isListening && areArgumentsReplaced))
            {
                this.isFollowing = isListening;
                this.visit++;
                if (isListening)
                {
                    this.FollowAll();
                }

                this.UnfollowOthers(ref foreignTexts);
            }

            // Also those followed before: the thread that followed them may not have added the handler yet, and this caller must not return
            // before there is one.
            foreach (var key in this.links.Keys)
            {
                if (key is ForeignLiveText foreignText)
                {
                    (foreignTexts ??= new List<ForeignLiveText>()).Add(foreignText);
                }
            }
        }

        if (foreignTexts != null)
        {
            foreach (var foreignText in foreignTexts)
            {
                foreignText.Attach();
                foreignText.Detach();
            }
        }
    }

    /// <summary>
    /// Follows every live text below the translation. Each is subscribed before its arguments are read, so that an argument set meanwhile is
    /// found or announced.
    /// </summary>
    private void FollowAll()
    {
        var pending = new List<LiveValue> { this.target };
        var arguments = new List<ILocalized>();
        for (var i = 0; i < pending.Count; i++)
        {
            arguments.Clear();
            pending[i].CollectLiveArguments(arguments);
            foreach (var argument in arguments)
            {
                if (argument is not ILiveValueOwner { LiveValue: var liveValue })
                {
                    var foreignText = ForeignLiveText.For(argument);
                    if (!this.Visit(foreignText, out _))
                    {
                        this.links.Add(foreignText, new Link(foreignText.Follow(this.argumentChangedHandler, this.owner), this.visit));
                    }

                    continue;
                }

                if (ReferenceEquals(liveValue, this.target))
                {
                    continue;
                }

                if (!this.Visit(liveValue, out var isVisited))
                {
                    this.links.Add(liveValue, new Link(liveValue.InputChanged.Subscribe(this.argumentChangedHandler, this.owner), this.visit));
                }

                if (!isVisited)
                {
                    pending.Add(liveValue);
                }

                var otherManager = argument.Manager;
                if (!ReferenceEquals(otherManager, this.manager) && !this.Visit(otherManager, out _))
                {
                    this.links.Add(otherManager, new Link(otherManager.LiveValues.Subscribe(this.localizationInvalidatedHandler, this.owner), this.visit));
                }
            }
        }
    }

    /// <summary>
    /// Marks a live text or a manager as found by the current visit.
    /// </summary>
    /// <returns><see langword="true"/> if it is followed already.</returns>
    private bool Visit(object key, out bool isVisited)
    {
        if (!this.links.TryGetValue(key, out var link))
        {
            isVisited = false;
            return false;
        }

        isVisited = link.Visit == this.visit;
        link.Visit = this.visit;
        return true;
    }

    private void UnfollowOthers(ref List<ForeignLiveText>? foreignTexts)
    {
        List<object>? others = null;
        foreach (var pair in this.links)
        {
            if (pair.Value.Visit != this.visit)
            {
                (others ??= new List<object>()).Add(pair.Key);
            }
        }

        if (others is null)
        {
            return;
        }

        foreach (var key in others)
        {
            if (key is ForeignLiveText foreignText)
            {
                foreignText.Unfollow();
                (foreignTexts ??= new List<ForeignLiveText>()).Add(foreignText);
            }

            this.links[key].Subscription.Unsubscribe();
            this.links.Remove(key);
        }
    }

    /// <summary>
    /// The subscription to one live text or manager.
    /// </summary>
    private sealed class Link
    {
        public Link(Subscription subscription, int visit)
        {
            this.Subscription = subscription;
            this.Visit = visit;
        }

        public Subscription Subscription { get; }

        /// <summary>
        /// Gets or sets the number of the last visit that found it.
        /// </summary>
        public int Visit { get; set; }
    }
}
