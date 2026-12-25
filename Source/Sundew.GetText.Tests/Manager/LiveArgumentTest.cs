// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveArgumentTest.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Tests.Manager;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using AwesomeAssertions;
using Sundew.Base.Notifications;
using Sundew.GetText.Tests.Infrastructure;
using TUnit.Core;

/// <summary>
/// A live text with another live text as an argument changes with it.
/// </summary>
/// <remarks>
/// The tests count notifications, so they must not run alongside tests that register catalogs of looked-up domains, which invalidate
/// every manager.
/// </remarks>
[NotInParallel("CatalogRefresh")]
public class LiveArgumentTest
{
    private const string Domain = "LiveArguments";
    private static readonly Dictionary<string, ICatalogSource> Catalogs = new()
    {
        [Domain] = new DictionaryCatalogSource()
            .Add("da", "Found {files}", "Fandt {files}")
            .Add("fr", "Found {files}", "Trouvé {files}")
            .Add("da", "{0} file", "{0} fil", "{0} filer")
            .Add("fr", "{0} file", "{0} fichier", "{0} fichiers")
            .Add("da", "Status: {found}", "Tilstand: {found}")
            .Add("fr", "Status: {found}", "État : {found}")
            .Add("da", "Hello {0}", "Hej {0}")
            .Add("fr", "Hello {0}", "Bonjour {0}")
            .Add("da", "Open", "Åbn")
            .Add("fr", "Open", "Ouvrir"),
    };

    [Test]
    public void Shorthand_When_ALiveArgumentChanges_Then_EveryKindOfTextShowsItAndAnnouncesItOnce()
    {
        // Without a catalog, so the texts are the msgids.
        var files = LN("{0} file", "{0} files", 1);
        var count = 2;
        ILocalized[] texts = { L($"Found {files}"), LC("Search", $"Found {files}"), LN($"{count} folder with {files}", $"{count} folders with {files}", count), LNC("Search", $"{count} folder with {files}", $"{count} folders with {files}", count) };
        var changes = texts.Select(RecordChanges).ToArray();
        texts.Select(x => x.Text).Should().Equal("Found 1 file", "Found 1 file", "2 folders with 1 file", "2 folders with 1 file");

        files.Count = 3;

        texts.Select(x => x.Text).Should().Equal("Found 3 files", "Found 3 files", "2 folders with 3 files", "2 folders with 3 files");
        changes.Should().AllSatisfy(x => x.Should().ContainSingle());
        changes.Select(x => x[0]).Should().Equal("Text=Found 3 files", "Text=Found 3 files", "Text=2 folders with 3 files", "Text=2 folders with 3 files");
    }

    [Test]
    public void Manager_When_ALiveArgumentChanges_Then_EveryKindOfTextFollows()
    {
        var manager = CreateManager();
        var files = CreateFiles(manager, 1);
        var format = manager.Format(Domain, "Hello {0}");
        format[0] = files;
        var particularFormat = manager.ParticularFormat(Domain, "Search", "Hello {0} and {1}");
        particularFormat[1] = files;
        ILocalized[] texts =
        {
            manager.Text(Domain, $"Found {files}"),
            manager.Particular(Domain, "Search", $"Found {files}"),
            manager.Plural(Domain, $"one in {files}", $"many in {files}", 2),
            manager.Plural(Domain, "one", $"many in {files}", 2),
            manager.ParticularPlural(Domain, "Search", $"one in {files}", $"many in {files}", 1),
            manager.Format(Domain, $"Found {files}"),
            manager.ParticularFormat(Domain, "Search", $"Found {files}"),
            format,
            particularFormat,
        };
        var changes = texts.Select(RecordChanges).ToArray();

        files.Count = 3;

        string[] expected = { "Fandt 3 filer", "Found 3 filer", "many in 3 filer", "many in 3 filer", "one in 3 filer", "Fandt 3 filer", "Found 3 filer", "Hej 3 filer", "Hello  and 3 filer" };
        texts.Select(x => x.Text).Should().Equal(expected);
        changes.Select(x => string.Join("|", x)).Should().Equal(expected.Select(x => "Text=" + x));
    }

    [Test]
    public void Argument_When_ItIsAnyKindOfLiveText_Then_ItIsFollowed()
    {
        var manager = CreateManager();
        var format = manager.Format(Domain, "Hello {0}");
        format[0] = "Ann";
        var status = manager.EnumText(Status.Idle);
        var plural = CreateFiles(manager, 1);
        var text = manager.Text(Domain, $"{format}, {status}, {plural}");
        var changes = RecordChanges(text);

        format[0] = "Bo";
        status.Member = Status.InProgress;
        plural.Count = 2;

        changes.Should().Equal("Text=Hej Bo, Ledig, 1 fil", "Text=Hej Bo, I gang, 1 fil", "Text=Hej Bo, I gang, 2 filer");
    }

    [Test]
    public void Text_When_NobodyListens_Then_ItIsCurrentOnReadAndNothingIsSubscribed()
    {
        var manager = CreateManager();
        var files = CreateFiles(manager, 1);
        var found = manager.Text(Domain, $"Found {files}");
        var status = manager.Text(Domain, $"Status: {found}");
        status.Text.Should().Be("Tilstand: Fandt 1 fil");

        files.Count = 2;

        status.Text.Should().Be("Tilstand: Fandt 2 filer");
        found.Text.Should().Be("Fandt 2 filer");
        SubscriptionCount(files).Should().Be(0);
        SubscriptionCount(found).Should().Be(0);
        SubscriptionCount(status).Should().Be(0);
    }

    [Test]
    public void Text_When_ItIsReadAgain_Then_TheSameStringIsReturnedUntilTheArgumentChanges()
    {
        var files = CreateFiles(CreateManager(), 1);
        var found = files.Manager.Text(Domain, $"Found {files}");

        var first = found.Text;

        found.Text.Should().BeSameAs(first);
        files.Count = 2;
        found.Text.Should().NotBe(first);
    }

    [Test]
    public void PropertyChanged_When_HandlersAreAddedAndRemoved_Then_TheTextFollowsOnlyWhileOneIsAttached()
    {
        var manager = CreateManager();
        var files = CreateFiles(manager, 1);
        var found = manager.Text(Domain, $"Found {files}");
        var status = manager.Text(Domain, $"Status: {found}");
        PropertyChangedEventHandler first = (_, _) => { };
        PropertyChangedEventHandler second = (_, _) => { };

        status.PropertyChanged += first;
        status.PropertyChanged += second;

        // The manager and the two live texts below; those do not start to listen themselves.
        SubscriptionCount(status).Should().Be(3);
        SubscriptionCount(found).Should().Be(0);
        SubscriptionCount(files).Should().Be(0);
        status.PropertyChanged -= first;
        SubscriptionCount(status).Should().Be(3);
        status.PropertyChanged -= second;
        SubscriptionCount(status).Should().Be(0);

        var values = new List<string>();
        using (status.Subscribe(new DelegateObserver(values.Add)))
        {
            SubscriptionCount(status).Should().Be(3);
            files.Count = 2;
        }

        SubscriptionCount(status).Should().Be(0);
        files.Count = 3;
        values.Should().Equal("Tilstand: Fandt 1 fil", "Tilstand: Fandt 2 filer");
    }

    [Test]
    public void Argument_When_ItIsSeveralLevelsBelow_Then_EveryLevelAnnouncesTheChangeOnce()
    {
        var manager = CreateManager();
        var files = CreateFiles(manager, 1);
        var found = manager.Text(Domain, $"Found {files}");
        var status = manager.Text(Domain, $"Status: {found}");
        var hello = manager.Format(Domain, "Hello {0}");
        hello[0] = status;
        var changes = new List<string>();
        foreach (var text in new ILocalized[] { hello, found, files, status })
        {
            text.PropertyChanged += (sender, e) => changes.Add(e.PropertyName + "=" + ((ILocalized)sender!).Text);
        }

        files.Count = 2;

        changes.Should().BeEquivalentTo("Count=2 filer", "Text=2 filer", "Text=Fandt 2 filer", "Text=Tilstand: Fandt 2 filer", "Text=Hej Tilstand: Fandt 2 filer");
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public void Culture_When_TheTextAndItsArgumentAreBothListenedTo_Then_EachAnnouncesTheNewTextOnceWhateverTheOrder(bool isArgumentFirst)
    {
        var manager = CreateManager();
        var files = CreateFiles(manager, 2);
        var found = manager.Text(Domain, $"Found {files}");
        var status = manager.Text(Domain, $"Status: {found}");
        ILocalized[] texts = { files, found, status };
        var changes = new Dictionary<ILocalized, List<string>>();
        foreach (var text in isArgumentFirst ? texts.AsEnumerable() : Enumerable.Reverse(texts))
        {
            changes[text] = RecordChanges(text);
            text.Subscribe(new DelegateObserver(x => changes[text].Add(x)));
            changes[text].Clear();
        }

        manager.Culture = Cultures.French;

        changes[files].Should().Equal("Text=2 fichiers", "2 fichiers");
        changes[found].Should().Equal("Text=Trouvé 2 fichiers", "Trouvé 2 fichiers");
        changes[status].Should().Equal("Text=État : Trouvé 2 fichiers", "État : Trouvé 2 fichiers");

        // A language without another text is announced as well, as it is without live arguments.
        manager.Culture = Cultures.Get("fr-FR");
        changes[status].Should().HaveCount(4);
        files.Count = 3;
        changes[status].Should().HaveCount(6).And.EndWith("État : Trouvé 3 fichiers");
    }

    [Test]
    public void RegisterCatalogs_When_ADomainOfBothChanges_Then_TheTextAnnouncesItOnce()
    {
        var domain = "Test." + Guid.NewGuid().ToString("N");
        var manager = new LocalizationManager(Cultures.Danish);
        var other = new LocalizationManager(Cultures.Danish);
        var open = other.Text(domain, "Open");
        var found = manager.Text(domain, $"Found {open}");
        var changes = RecordChanges(found);
        found.Text.Should().Be("Found Open");

        using var registration = LocalizationManager.RegisterCatalogs(domain, new DictionaryCatalogSource().Add("da", "Open", "Åbn").Add("da", "Found {open}", "Fandt {open}"));

        changes.Should().Equal("Text=Fandt Åbn");
    }

    [Test]
    public void Argument_When_ItHasAnotherManager_Then_TheTextFollowsTheLanguageOfBoth()
    {
        var manager = CreateManager();
        var preview = CreateManager();
        var files = CreateFiles(preview, 2);
        var found = manager.Text(Domain, $"Found {files}");
        var status = manager.Text(Domain, $"Status: {found}");
        var changes = RecordChanges(status);

        preview.Culture = Cultures.French;
        manager.Culture = Cultures.French;
        preview.Culture = Cultures.Danish;

        changes.Should().Equal("Text=Tilstand: Fandt 2 fichiers", "Text=État : Trouvé 2 fichiers", "Text=État : Trouvé 2 filer");
    }

    [Test]
    public void Indexer_When_ALiveArgumentIsReplaced_Then_OnlyTheNewOneIsFollowed()
    {
        var manager = CreateManager();
        var first = CreateFiles(manager, 1);
        var second = CreateFiles(manager, 2);
        var hello = manager.Format(Domain, "Hello {0}");
        var changes = RecordChanges(hello);

        hello[0] = first;
        first.Count = 11;
        hello[0] = second;
        first.Count = 12;
        second.Count = 22;
        hello[0] = "Ann";
        second.Count = 23;
        SubscriptionCount(hello).Should().Be(1);
        hello[0] = first;

        changes.Should().Equal("Text=Hej 1 fil", "Text=Hej 11 filer", "Text=Hej 2 filer", "Text=Hej 22 filer", "Text=Hej Ann", "Text=Hej 12 filer");
    }

    [Test]
    public void Indexer_When_AnArgumentOfAnArgumentIsReplaced_Then_OnlyTheNewOneIsFollowed()
    {
        var manager = CreateManager();
        var first = CreateFiles(manager, 1);
        var second = CreateFiles(manager, 2);
        var hello = manager.Format(Domain, "Hello {0}");
        hello[0] = first;
        var status = manager.Text(Domain, $"Found {hello}");
        var changes = RecordChanges(status);

        hello[0] = second;
        first.Count = 11;
        second.Count = 22;
        hello[0] = manager.Format(Domain, $"Found {second}");
        second.Count = 23;

        changes.Should().Equal("Text=Found Hej 2 filer", "Text=Found Hej 22 filer", "Text=Found Hej Found 22 filer", "Text=Found Hej Found 23 filer");
    }

    [Test]
    public void Count_When_APluralHasALiveArgument_Then_BothAreFollowed()
    {
        var manager = CreateManager();
        var files = CreateFiles(manager, 1);
        var count = 1;
        var folders = manager.Plural(Domain, $"{count} folder with {files}", $"{count} folders with {files}", count);
        var changes = RecordChanges(folders);

        files.Count = 3;
        folders.Count = 2;
        files.Count = 4;

        changes.Should().Equal("Text=1 folder with 3 filer", "Count=2 folders with 3 filer", "Text=2 folders with 3 filer", "Text=2 folders with 4 filer");
        folders.Arguments.Should().Equal(2, files);
    }

    [Test]
    public void PropertyChanged_When_TheTextOfTheArgumentStaysTheSame_Then_ItIsNotRaised()
    {
        var manager = CreateManager();
        var hello = manager.Format(Domain, "Hello {0}");
        hello[0] = "Ann";
        var found = manager.Text(Domain, $"Found {hello}");
        var changes = RecordChanges(found);
        hello[0] = "Bo";

        hello[0] = "Bo";

        changes.Should().Equal("Text=Found Hej Bo");
    }

    [Test]
    public void PropertyChanged_When_TheTextStaysTheSame_Then_OnlyTheFirstChangeAfterAListenerWasAddedRaisesIt()
    {
        // What a new listener has read is not known, so the first change is announced to it even if the text is the one it has.
        var manager = CreateManager();
        var status = manager.Plural(Domain, "ready", "all ready", 2);
        var found = manager.Text(Domain, $"Status: {status}");
        var changes = RecordChanges(found);

        status.Count = 3;
        status.Count = 4;
        status.Count = 5;

        changes.Should().Equal("Text=Status: all ready");
    }

    [Test]
    public void PropertyChanged_When_ATextIsUsedTwice_Then_ItIsAnnouncedOnce()
    {
        var manager = CreateManager();
        var files = CreateFiles(manager, 1);
        var left = manager.Text(Domain, $"Found {files}");
        var right = manager.Text(Domain, $"Status: {files}");
        var both = manager.Text(Domain, $"{left}, {right}, {files}");
        var changes = RecordChanges(both);

        files.Count = 2;

        changes.Should().Equal("Text=Fandt 2 filer, Status: 2 filer, 2 filer");
    }

    [Test]
    public void GetString_When_ALiveArgumentChangesLater_Then_TheStringStaysAsItIs()
    {
        var manager = CreateManager();
        var files = CreateFiles(manager, 1);

        var found = manager.GetString(Domain, $"Found {files}");
        files.Count = 2;

        found.Should().Be("Fandt 1 fil");
        manager.GetString(Domain, $"Found {files}").Should().Be("Fandt 2 filer");
    }

    [Test]
    public void Collect_When_TextsWithALiveArgumentAreUnreferenced_Then_TheArgumentDoesNotKeepThemAlive()
    {
        var manager = CreateManager();
        var files = CreateFiles(manager, 1);
        var foreign = new ForeignText(manager, () => "x");
        var notifications = new StrongBox<int>();
        var references = CreateListened(1_000, files, foreign, notifications);

        Collect();
        files.Count = 2;
        foreign.HandlerCount.Should().Be(1);
        foreign.Raise();

        references.Count(x => x.TryGetTarget(out _)).Should().Be(0);
        notifications.Value.Should().Be(0);
        foreign.HandlerCount.Should().Be(0);
    }

    [Test]
    public void Collect_When_OnlyTheTextIsReferenced_Then_ItKeepsItsArgumentsAndTheirChangesArrive()
    {
        var manager = CreateManager();
        var (hello, files) = CreateNested(manager);
        var changes = RecordChanges(hello);

        Collect();
        hello.Text.Should().Be("Hej Fandt 1 fil");
        files.TryGetTarget(out var target).Should().BeTrue();
        target!.Count = 2;

        changes.Should().Equal("Text=Hej Fandt 2 filer");
        hello[0] = null;
        target = null;
        ReleaseAndCheck(files);
        GC.KeepAlive(hello);
    }

    [Test]
    public void ForeignText_When_ItRaisesForItsText_Then_ItIsFollowedAndItsHandlerIsRemovedWithTheLastListener()
    {
        var manager = CreateManager();
        var value = "one";
        var foreign = new ForeignText(manager, () => value);
        var first = manager.Text(Domain, $"Found {foreign}");
        var second = manager.Text(Domain, $"Status: {first}");
        first.Text.Should().Be("Found one");
        value = "two";
        first.Text.Should().Be("Found two");
        foreign.HandlerCount.Should().Be(0);
        var changes = new List<string>();
        PropertyChangedEventHandler handler = (sender, _) => changes.Add(((ILocalized)sender!).Text);
        first.PropertyChanged += handler;
        second.PropertyChanged += handler;
        foreign.HandlerCount.Should().Be(1);

        value = "three";
        foreign.Raise("Other");
        changes.Should().BeEmpty();
        foreign.Raise();
        foreign.Raise(null);

        changes.Should().Equal("Found three", "Status: Found three");
        first.PropertyChanged -= handler;
        foreign.HandlerCount.Should().Be(1);
        second.PropertyChanged -= handler;
        foreign.HandlerCount.Should().Be(0);
        second.PropertyChanged += handler;
        value = "four";
        foreign.Raise();
        changes.Should().HaveCount(3).And.EndWith("Status: Found four");
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public void ForeignText_When_ItRaisesForALanguageChange_Then_TheTextIsAnnouncedOnce(bool isForeignTextFirst)
    {
        var manager = CreateManager();
        var foreign = new ForeignText(manager, () => manager.GetString(Domain, "Open"));
        var found = manager.Text(Domain, $"Found {foreign}");
        var changes = new List<string>();
        if (isForeignTextFirst)
        {
            // Told by the manager before the text is.
            var open = manager.Text(Domain, "Open");
            open.PropertyChanged += (_, _) => foreign.Raise();
            changes = RecordChanges(found);
            manager.Culture = Cultures.French;
            GC.KeepAlive(open);
        }
        else
        {
            changes = RecordChanges(found);
            var owner = new Owner();
            manager.LocalizationInvalidated.Subscribe(
                (_, _, _) =>
                {
                    foreign.Raise();
                    return default;
                },
                owner);
            manager.Culture = Cultures.French;
            GC.KeepAlive(owner);
        }

        changes.Should().Equal("Text=Found Ouvrir");
    }

    [Test]
    public void ForeignText_When_ItsTextIsNull_Then_NothingIsShown()
    {
        var manager = CreateManager();
        var foreign = new ForeignText(manager, () => null!);

        manager.Text(Domain, $"Found {foreign}!").Text.Should().Be("Found !");
    }

    [Test]
    public void ForeignText_When_ReadingItChangesAnotherArgument_Then_TheListenersOfThatOneReadTheNewText()
    {
        var manager = CreateManager();
        var files = CreateFiles(manager, 1);
        var found = manager.Text(Domain, $"Found {files}");
        var foreign = new ForeignText(manager, () =>
        {
            files.Count = 5;
            return "foreign";
        });
        var changes = RecordChanges(found);
        var both = manager.Text(Domain, $"{found}, {foreign}");
        var again = manager.Text(Domain, $"again {both}");

        var text = manager.Text(Domain, $"{both}, {again}").Text;

        changes.Should().Equal("Text=Fandt 5 filer");
        text.Should().EndWith("again Fandt 5 filer, foreign", "a text read before the change is compared again");
        both.Text.Should().Be("Fandt 5 filer, foreign");
    }

    [Test]
    public void ForeignText_When_ReadingItChangesAnotherOne_Then_TheListenersOfThatOneReadTheNewText()
    {
        var manager = CreateManager();
        var value = 1;
        var changed = new ForeignText(manager, () => value.ToString(Cultures.English));
        var status = manager.Text(Domain, $"Status: {changed}");
        var foreign = new ForeignText(manager, () =>
        {
            if (value == 1)
            {
                value = 5;
                changed.Raise();
            }

            return "foreign";
        });
        var changes = RecordChanges(status);

        _ = manager.Text(Domain, $"{status}, {foreign}").Text;

        changes.Should().Equal("Text=Status: 5");
    }

    [Test]
    public void ForeignText_When_ReadingItChangesAnotherArgumentEachTime_Then_ReadingEnds()
    {
        var manager = CreateManager();
        var files = CreateFiles(manager, 1);
        var foreign = new ForeignText(manager, () => (++files.Count).ToString(Cultures.English));
        var both = manager.Text(Domain, $"{files}, {foreign}");
        var changes = 0;
        both.PropertyChanged += (_, _) => _ = ++changes > 1000 ? throw new InvalidOperationException("The listener is told without an end.") : both.Text;
        both.Subscribe(new DelegateObserver(_ => { }));

        files.Count = 100;

        files.Count.Should().BeGreaterThan(100);
    }

    [Test]
    public void Listener_When_ItThrowsForAnArgument_Then_TheOthersAreToldAndTheSetterThrows()
    {
        var manager = CreateManager();
        var files = CreateFiles(manager, 1);
        var first = manager.Text(Domain, $"Found {files}");
        var second = manager.Text(Domain, $"Status: {files}");
        first.PropertyChanged += (_, _) => throw new InvalidOperationException("first");
        var changes = RecordChanges(second);

        var act = () => files.Count = 2;

        act.Should().Throw<InvalidOperationException>().WithMessage("first");
        changes.Should().Equal("Text=Status: 2 filer");
        files.Count.Should().Be(2);
        first.Text.Should().Be("Fandt 2 filer");
    }

    [Test]
    public void Listener_When_ThoseOfTheArgumentAndOfTheTextThrow_Then_TheSetterThrowsBoth()
    {
        var manager = CreateManager();
        var files = CreateFiles(manager, 1);
        var found = manager.Text(Domain, $"Found {files}");
        files.PropertyChanged += (_, e) => _ = e.PropertyName == nameof(LocalizedPlural.Text) ? throw new InvalidOperationException("argument") : 0;
        PropertyChangedEventHandler handler = (_, _) => throw new ArgumentException("text");
        found.PropertyChanged += handler;

        var act = () => files.Count = 2;

        act.Should().Throw<AggregateException>().Which.InnerExceptions.Select(x => x.Message).Should().Equal("argument", "text");
        found.PropertyChanged -= handler;
        act = () => files.Count = 3;
        act.Should().Throw<InvalidOperationException>("a single exception is rethrown as it is").WithMessage("argument");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void Listener_When_ItSetsAnInputOfTheTextOnEveryValue_Then_ItEnds(bool isTextNewEachTime)
    {
        // The usual protection of a listener that changes what it listens to. The value set inside it is announced too, so it is told again
        // when an argument is a live text, but not forever.
        var manager = CreateManager();
        var status = manager.Format(Domain, "Status: {0} {1}");
        status[0] = CreateFiles(manager, 1);
        var calls = 0;
        var isBusy = false;
        var values = new List<string>();
        using var first = status.Subscribe(new DelegateObserver(x =>
        {
            if (isBusy)
            {
                return;
            }

            if (++calls > 100)
            {
                throw new InvalidOperationException("The listener is told without an end.");
            }

            isBusy = true;
            status[1] = isTextNewEachTime ? calls : x.Length;
            isBusy = false;
        }));
        using var second = status.Subscribe(new DelegateObserver(values.Add));
        calls = 0;

        status[1] = 1000;

        calls.Should().BeInRange(1, 5);
        if (!isTextNewEachTime)
        {
            values.Should().EndWith(status.Text);
        }
    }

    [Test]
    public void Listener_When_ItSetsTheArgumentAgain_Then_EveryObserverEndsWithTheLastText()
    {
        var manager = CreateManager();
        var files = CreateFiles(manager, 1);
        var found = manager.Text(Domain, $"Found {files}");
        var values = new List<string>();
        using var first = found.Subscribe(new DelegateObserver(_ =>
        {
            if (files.Count == 2)
            {
                files.Count = 3;
            }
        }));
        using var second = found.Subscribe(new DelegateObserver(values.Add));

        files.Count = 2;

        values.Should().EndWith("Fandt 3 filer");
    }

    [Test]
    public void Text_When_ItIsAnArgumentOfItself_Then_ItShowsItsMsgIdThereAndCanBeFollowed()
    {
        var manager = CreateManager();
        var hello = manager.Format(Domain, "Hello {0}, {1}");
        using var trace = new TraceRecorder("Hello {0}, {1}");
        var changes = RecordChanges(hello);

        hello[0] = hello;
        hello[1] = "a";
        hello[1] = "b";

        hello.Text.Should().Be("Hello Hello {0}, {1}, b");
        hello.Text.Should().Be("Hello Hello {0}, {1}, b");
        changes.Should().Equal("Text=Hello Hello {0}, {1}, ", "Text=Hello Hello {0}, {1}, a", "Text=Hello Hello {0}, {1}, b");
        trace.Messages.Should().ContainSingle().Which.Should().Contain("is an argument of itself");
    }

    [Test]
    public void Text_When_TextsAreArgumentsOfEachOther_Then_AChangeOfOneIsAnnouncedOnceByEach()
    {
        var manager = CreateManager();
        var left = manager.Format(Domain, "left {0} {1}");
        var right = manager.Format(Domain, "right {0} {1}");
        left[0] = right;
        right[0] = left;
        var leftChanges = RecordChanges(left);
        var rightChanges = RecordChanges(right);

        left[1] = "x";
        right[1] = "y";

        left.Text.Should().Be("left right left {0} {1} y x");
        right.Text.Should().Be("right left right {0} {1} x y");
        leftChanges.Should().Equal("Text=left right left {0} {1}  x", "Text=left right left {0} {1} y x");
        rightChanges.Should().Equal("Text=right left right {0} {1} x ", "Text=right left right {0} {1} x y");
        manager.Culture = Cultures.French;
        leftChanges.Should().HaveCount(3);
        rightChanges.Should().HaveCount(3);
    }

    [Test]
    public void Text_When_ItsArgumentsAreArgumentsOfEachOther_Then_EachIsShownAsItIsReadOnItsOwn()
    {
        var manager = CreateManager();
        var left = manager.Format(Domain, "left {0}");
        var right = manager.Format(Domain, "right {0}");
        left[0] = right;
        right[0] = left;
        var both = manager.Text(Domain, $"{left}, {right}");

        both.Text.Should().Be("left right left {0}, right left right {0}");
        manager.Culture = Cultures.French;
        both.Text.Should().Be("left right left {0}, right left right {0}");
        both.Text.Should().Be($"{left.Text}, {right.Text}");
    }

    [Test]
    [Timeout(30_000)]
    public void Text_When_ManyTextsAreArgumentsOfEachOther_Then_ReadingEnds(CancellationToken cancellationToken)
    {
        // Every text has every text as an argument: the number of chains without a repetition is larger than 14!.
        const int count = 14;
        var manager = CreateManager();
        var pattern = string.Join(" ", Enumerable.Range(0, count).Select(x => "{" + x + "}"));
        var texts = Enumerable.Range(0, count).Select(_ => manager.Format(Domain, pattern)).ToArray();
        foreach (var text in texts)
        {
            for (var i = 0; i < count; i++)
            {
                text[i] = texts[i];
            }
        }

        var changes = RecordChanges(texts[0]);
        texts[1][0] = "x";

        texts[0].Text.Should().NotBeEmpty();
        changes.Count.Should().BeLessThanOrEqualTo(1);
    }

    [Test]
    [Timeout(30_000)]
    public void Text_When_ManyLevelsReachTheSameArgumentTwice_Then_ReadingEnds(CancellationToken cancellationToken)
    {
        // Read once for every way to it, the innermost text would be read 2^60 times.
        const int levels = 60;
        var manager = CreateManager();
        var name = manager.Format(Domain, "Hello {0}");
        name[0] = "Ann";
        var text = name;
        for (var i = 0; i < levels; i++)
        {
            var left = manager.Format(Domain, "{0}");
            left[0] = text;
            var right = manager.Format(Domain, "{0}");
            right[0] = text;
            text = manager.Format(Domain, null, "{0}", 2);
            text[0] = left;
            text[1] = right;
        }

        var changes = RecordChanges(text);
        name[0] = "Bo";

        changes.Should().Equal("Text=Hej Bo");
    }

    [Test]
    [Timeout(20_000)]
    public void Text_When_ManyLevelsReachAnArgumentThatRaisesWhenItIsRead_Then_ReadingEnds(CancellationToken cancellationToken)
    {
        // Each raise makes the texts read before be compared again, which must not multiply with every level.
        const int levels = 60;
        var manager = CreateManager();
        var reads = 0;
        ForeignText? foreign = null;
        foreign = new ForeignText(manager, () =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            reads++;
            foreign!.Raise();
            return "x";
        });
        var listened = manager.Text(Domain, $"{foreign}");
        listened.PropertyChanged += (_, _) => { };
        ILocalized text = foreign;
        for (var i = 0; i < levels; i++)
        {
            var left = manager.Format(Domain, "{0}");
            left[0] = text;
            var right = manager.Format(Domain, "{0}");
            right[0] = text;
            var both = manager.Format(Domain, null, "{0}", 2);
            both[0] = left;
            both[1] = right;
            text = both;
        }

        text.Text.Should().Be("x");
        reads.Should().BeLessThan(100_000);
        GC.KeepAlive(listened);
    }

    [Test]
    public void Text_When_TheChainOfArgumentsIsTooLongForTheStack_Then_ReadingEnds()
    {
        const int length = 100_000;
        var manager = CreateManager();
        var name = manager.Format(Domain, "Hello {0}");
        name[0] = "Ann";
        ILocalized text = name;
        for (var i = 0; i < length; i++)
        {
            text = manager.Text(Domain, $"{text}");
        }

        text.Text.Should().Be("{text}");
        var changes = RecordChanges(text);
        name[0] = "Bo";
        changes.Count.Should().BeLessThanOrEqualTo(1);
        manager.Culture = Cultures.French;
    }

    [Test]
    public void Text_When_ALongChainOfArgumentsFits_Then_ItIsFollowed()
    {
        const int length = 300;
        var manager = CreateManager();
        var name = manager.Format(Domain, "Hello {0}");
        name[0] = "Ann";
        ILocalized text = name;
        for (var i = 0; i < length; i++)
        {
            text = manager.Text(Domain, $"{text}");
        }

        var changes = RecordChanges(text);
        name[0] = "Bo";
        manager.Culture = Cultures.French;

        changes.Should().Equal("Text=Hej Bo", "Text=Bonjour Bo");
    }

    private static LocalizationManager CreateManager()
    {
        return new LocalizationManager(Cultures.Danish, Catalogs);
    }

    private static LocalizedPlural CreateFiles(LocalizationManager manager, long count)
    {
        return manager.Plural(Domain, "{0} file", "{0} files", count);
    }

    private static List<string> RecordChanges(ILocalized text)
    {
        var changes = new List<string>();
        text.PropertyChanged += (_, e) => changes.Add(e.PropertyName + "=" + text.Text);
        return changes;
    }

    private static int SubscriptionCount(INotificationOwner owner)
    {
        return owner.TargetSubscriptions.Count;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<ILocalized>[] CreateListened(int count, LocalizedPlural files, ForeignText foreign, StrongBox<int> notifications)
    {
        var references = new WeakReference<ILocalized>[count];
        for (var i = 0; i < count; i++)
        {
            var text = files.Manager.Text(Domain, $"Found {files} {foreign}");
            text.PropertyChanged += (_, _) => notifications.Value++;
            text.Subscribe(new DelegateObserver(_ => { }));
            references[i] = new WeakReference<ILocalized>(text);
        }

        return references;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (LocalizedFormat Hello, WeakReference<LocalizedPlural> Files) CreateNested(LocalizationManager manager)
    {
        var files = CreateFiles(manager, 1);
        var hello = manager.Format(Domain, "Hello {0}");
        hello[0] = manager.Text(Domain, $"Found {files}");
        return (hello, new WeakReference<LocalizedPlural>(files));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ReleaseAndCheck(WeakReference<LocalizedPlural> files)
    {
        Collect();
        files.TryGetTarget(out _).Should().BeFalse();
    }

    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    private sealed class Owner : INotificationOwner
    {
        public Subscriptions TargetSubscriptions { get; } = new Subscriptions();
    }
}
