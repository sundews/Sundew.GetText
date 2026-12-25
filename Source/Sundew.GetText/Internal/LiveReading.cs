// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LiveReading.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Internal;

using System;
using System.Runtime.CompilerServices;
using System.Threading;

/// <summary>
/// The live translations with live texts as arguments that are being read on a thread, each because the one before it has it as an argument.
/// It ends a chain that leads back to a text that is being read, and one that is too long for the stack.
/// </summary>
/// <remarks>
/// A text inside such a chain depends on where the chain was entered, so it is not kept; a text whose arguments were all read completely is.
/// </remarks>
internal sealed class LiveReading
{
    // Texts that have each other as an argument more than once make a number of chains that grows exponentially with the number of texts.
    private const int MaximumCuts = 1000;

    // The same goes for comparing them all again, if reading an argument makes a change every time.
    private const int MaximumRestarts = 100;
    private const int NoCut = int.MaxValue;
    private const int OutermostCut = -1;
    private static int instances;
    [ThreadStatic]
    private static LiveReading? current;
    private LiveValue?[] chain = new LiveValue?[8];
    private int[] cuts = new int[8];
    private int depth;
    private int cutCount;
    private int restartCount;
    private long pass = (long)Interlocked.Increment(ref instances) << 32;

    /// <summary>
    /// Gets the reading of the current thread.
    /// </summary>
    public static LiveReading Current => current ??= new LiveReading();

    /// <summary>
    /// Gets a number for the reading of one outermost text, which no other thread or reading has: a text that is reached twice by it is
    /// checked once, unless it is in a circle.
    /// </summary>
    public long Pass => this.pass;

    /// <summary>
    /// Starts reading a text.
    /// </summary>
    /// <param name="liveValue">The text.</param>
    /// <returns><see langword="true"/> if it can be read, followed by <see cref="Exit"/>; <see langword="false"/> if it is being read already or the chain is too long.</returns>
    public bool TryEnter(LiveValue liveValue)
    {
        if (this.depth == 0)
        {
            this.pass++;
            this.cutCount = 0;
            this.restartCount = 0;
        }
        else
        {
            for (var i = this.depth - 1; i >= 0; i--)
            {
                if (ReferenceEquals(this.chain[i], liveValue))
                {
                    this.cutCount++;
                    this.Cut(i);
                    return false;
                }
            }

            if (this.cutCount >= MaximumCuts || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
            {
                this.Cut(OutermostCut);
                return false;
            }
        }

        if (this.depth == this.chain.Length)
        {
            Array.Resize(ref this.chain, this.depth * 2);
            Array.Resize(ref this.cuts, this.depth * 2);
        }

        this.chain[this.depth] = liveValue;
        this.cuts[this.depth] = NoCut;
        this.depth++;
        return true;
    }

    /// <summary>
    /// Ends reading the innermost text.
    /// </summary>
    /// <param name="isInCircle">Gets a value indicating whether the text is an argument of itself, so that it is another one inside its circle.</param>
    /// <returns><see langword="true"/> if the text does not depend on the texts being read around it, so that it can be kept.</returns>
    public bool Exit(out bool isInCircle)
    {
        this.depth--;
        this.chain[this.depth] = null;
        var cut = this.cuts[this.depth];
        isInCircle = cut != NoCut;
        if (!isInCircle || cut == this.depth)
        {
            return true;
        }

        this.Cut(cut);
        return false;
    }

    /// <summary>
    /// Starts a new <see cref="Pass"/> when a change was seen or made, so that the texts checked before are checked again: reading an argument
    /// may run code of the application, which may change another one.
    /// </summary>
    public void Restart()
    {
        if (this.restartCount < MaximumRestarts)
        {
            this.restartCount++;
            this.pass++;
        }
    }

    private void Cut(int index)
    {
        if (this.depth > 0)
        {
            this.cuts[this.depth - 1] = Math.Min(this.cuts[this.depth - 1], index);
        }
    }
}
