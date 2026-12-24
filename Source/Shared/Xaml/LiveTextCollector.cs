// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveTextCollector.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System.Collections.Generic;
using System.Globalization;

/// <summary>
/// The live texts one translation showed, each once (by reference), with the text it showed: the Value, the Converter's result or an
/// argument that is an <see cref="ILocalized"/>. A <see cref="LiveTextFollower"/> follows them.
/// </summary>
internal sealed class LiveTextCollector
{
    private ILocalized? first;
    private string firstText = string.Empty;
    private List<KeyValuePair<ILocalized, string>>? more;

    /// <summary>
    /// Initializes a new instance of the <see cref="LiveTextCollector"/> class for a translation whose language is not recorded.
    /// </summary>
    public LiveTextCollector()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="LiveTextCollector"/> class for a translation by a manager, and records the manager's
    /// language before the translation reads it.
    /// </summary>
    /// <param name="manager">The manager of the usage.</param>
    public LiveTextCollector(LocalizationManager manager)
    {
        this.Manager = manager;
        this.Culture = manager.Culture;
    }

    /// <summary>
    /// Gets the manager of the usage, or <see langword="null"/> when it is not recorded.
    /// </summary>
    public LocalizationManager? Manager { get; }

    /// <summary>
    /// Gets the manager's language when the translation started, or <see langword="null"/> when it is not recorded.
    /// </summary>
    public CultureInfo? Culture { get; }

    /// <summary>
    /// Gets the number of live texts shown.
    /// </summary>
    public int Count => this.first is null ? 0 : 1 + (this.more?.Count ?? 0);

    /// <summary>
    /// Gets a live text shown, by its index.
    /// </summary>
    /// <param name="index">The index.</param>
    /// <returns>The live text.</returns>
    public ILocalized this[int index] => index == 0 ? this.first! : this.more![index - 1].Key;

    /// <summary>
    /// Gets the text a live text showed, by its index.
    /// </summary>
    /// <param name="index">The index.</param>
    /// <returns>The text it showed.</returns>
    public string ShownText(int index)
    {
        return index == 0 ? this.firstText : this.more![index - 1].Value;
    }

    /// <summary>
    /// Reads the current text of a live text once and records the live text with it, unless it is recorded already.
    /// </summary>
    /// <param name="live">The live text.</param>
    /// <returns>The text to show.</returns>
    public string Show(ILocalized live)
    {
        var index = this.IndexOf(live);
        if (index >= 0)
        {
            return this.ShownText(index);
        }

        var text = live.Text ?? string.Empty;
        if (this.first is null)
        {
            this.first = live;
            this.firstText = text;
        }
        else
        {
            (this.more ??= new List<KeyValuePair<ILocalized, string>>(2)).Add(new KeyValuePair<ILocalized, string>(live, text));
        }

        return text;
    }

    /// <summary>
    /// Replaces each live text among the arguments of a text by the text it shows, and records it.
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    public void ShowArguments(object?[] arguments)
    {
        for (var index = 0; index < arguments.Length; index++)
        {
            if (arguments[index] is ILocalized live)
            {
                arguments[index] = this.Show(live);
            }
        }
    }

    private int IndexOf(ILocalized live)
    {
        if (this.first is null)
        {
            return -1;
        }

        if (ReferenceEquals(this.first, live))
        {
            return 0;
        }

        if (this.more != null)
        {
            for (var index = 0; index < this.more.Count; index++)
            {
                if (ReferenceEquals(this.more[index].Key, live))
                {
                    return index + 1;
                }
            }
        }

        return -1;
    }
}
