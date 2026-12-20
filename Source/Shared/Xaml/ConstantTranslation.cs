// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConstantTranslation.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.ComponentModel;
using System.Threading;

/// <summary>
/// The live translation of a usage with constant values, such as <c>{Binding Source={sgt:Localize 'Signed in as {0}', Carol}}</c>
/// (decision 20): formatted with its constants, a plural counted by its constant count, an enum or text Value translated, the same as
/// the usage shows when it is not a Source; <see cref="Value"/> follows the language.
/// </summary>
internal sealed class ConstantTranslation : LocalizationNotifier, ILocalized
{
    private static readonly PropertyChangedEventArgs ValueChangedEventArgs = new PropertyChangedEventArgs(nameof(Value));
    private readonly LocalizationRequest request;
    private readonly ArgumentInput input;
    private readonly ArgumentNameEntry entry;
    private IObserver<string>[] observers = Array.Empty<IObserver<string>>();
    private Snapshot? snapshot;

    /// <summary>
    /// Initializes a new instance of the <see cref="ConstantTranslation"/> class.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="manager">The manager.</param>
    /// <param name="input">The constants.</param>
    /// <param name="entry">The argument names.</param>
    /// <param name="uiThread">The UI thread to raise changes on.</param>
    public ConstantTranslation(LocalizationRequest request, LocalizationManager manager, ArgumentInput input, ArgumentNameEntry entry, IUiThread uiThread)
        : base(uiThread, ValueChangedEventArgs)
    {
        this.request = request;
        this.Manager = manager;
        this.input = input;
        this.entry = entry;
        this.Listen(manager);
    }

    /// <inheritdoc/>
    public LocalizationManager Manager { get; }

    /// <summary>
    /// Gets the current translation, translated again after the manager's texts were invalidated.
    /// </summary>
    public string Value
    {
        get
        {
            var version = this.Version;
            var current = Volatile.Read(ref this.snapshot);
            if (current != null && current.Version == version)
            {
                return current.Value;
            }

            var value = this.request.Translate(this.Manager, this.input, this.entry);
            Volatile.Write(ref this.snapshot, new Snapshot(version, value));
            return value;
        }
    }

    /// <inheritdoc/>
    public IDisposable Subscribe(IObserver<string> observer)
    {
        if (observer is null)
        {
            throw new ArgumentNullException(nameof(observer));
        }

        lock (this.request)
        {
            var updated = new IObserver<string>[this.observers.Length + 1];
            this.observers.CopyTo(updated, 0);
            updated[updated.Length - 1] = observer;
            Volatile.Write(ref this.observers, updated);
        }

        observer.OnNext(this.Value);
        return new Unsubscriber(this, observer);
    }

    /// <summary>
    /// Returns the current <see cref="Value"/>.
    /// </summary>
    /// <returns>The current translation.</returns>
    public override string ToString()
    {
        return this.Value;
    }

    /// <inheritdoc/>
    protected override void Raise()
    {
        base.Raise();
        var observers = Volatile.Read(ref this.observers);
        if (observers.Length != 0)
        {
            var value = this.Value;
            foreach (var observer in observers)
            {
                observer.OnNext(value);
            }
        }
    }

    private void Unsubscribe(IObserver<string> observer)
    {
        lock (this.request)
        {
            var index = Array.IndexOf(this.observers, observer);
            if (index < 0)
            {
                return;
            }

            var updated = new IObserver<string>[this.observers.Length - 1];
            Array.Copy(this.observers, 0, updated, 0, index);
            Array.Copy(this.observers, index + 1, updated, index, updated.Length - index);
            Volatile.Write(ref this.observers, updated);
        }
    }

    /// <summary>
    /// A translation and the version of the manager's texts it was made in.
    /// </summary>
    private sealed class Snapshot
    {
        public Snapshot(int version, string value)
        {
            this.Version = version;
            this.Value = value;
        }

        public int Version { get; }

        public string Value { get; }
    }

    /// <summary>
    /// Removes an observer when disposed.
    /// </summary>
    private sealed class Unsubscriber : IDisposable
    {
        private readonly IObserver<string> observer;
        private ConstantTranslation? owner;

        public Unsubscriber(ConstantTranslation owner, IObserver<string> observer)
        {
            this.owner = owner;
            this.observer = observer;
        }

        public void Dispose()
        {
            Interlocked.Exchange(ref this.owner, null)?.Unsubscribe(this.observer);
        }
    }
}
