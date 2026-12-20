// --------------------------------------------------------------------------------------------------------------------
// <copyright file="KnownPluralFormulas.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Plural.Formulas;

using System.Collections.Generic;
#if NETSTANDARD2_0
using Evaluator = System.Func<long, int>;
#else
using Evaluator = Sundew.GetText.Plural.PluralRuleEvaluatorDelegate;
#endif

/// <summary>
/// The standard gettext plural formulas as C# methods, and a table from their canonical text to the method.
/// </summary>
/// <remarks>
/// <para>Every method evaluates <c>unchecked((ulong)number)</c>, as gettext evaluates <c>unsigned long int n</c> (decision 21).</para>
/// <para>Shared with Sundew.GetText.Generator (netstandard2.0), which only needs the canonical texts to leave the built-in formulas out.
/// There the table holds <see cref="System.Func{T, TResult}"/>; in Sundew.GetText (which never targets netstandard2.0) it holds
/// <c>PluralRuleEvaluatorDelegate</c>, so the methods are used without a wrapping delegate.</para>
/// </remarks>
internal static class KnownPluralFormulas
{
    /// <summary>
    /// The canonical text (<see cref="PluralFormulaText.Canonical"/>) of every built-in formula and its method.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, Evaluator> ByCanonicalText = new Dictionary<string, Evaluator>
    {
        { "n!=1", NotOne },
        { "n>1", French },
        { "0", OneForm },
        { "n==1?0:n%10>=2&&n%10<=4&&(n%100<10||n%100>=20)?1:2", Polish },
        { "n==1?0:n%10>=2&&n%10<=4&&(n%100<12||n%100>14)?1:2", PolishOld },
        { "n%10==1&&n%100!=11?0:n%10>=2&&n%10<=4&&(n%100<10||n%100>=20)?1:2", Russian },
        { "n%100/10==1?2:n%10==1?0:(n+9)%10>3?2:1", RussianOld },
        { "n==1?0:n>=2&&n<=4?1:2", Czech },
        { "n==0?0:n==1?1:n==2?2:n%100>=3&&n%100<=10?3:n%100>=11?4:5", Arabic },
        { "n==1?0:n==2?1:n>2&&n<7?2:n>6&&n<11?3:4", Irish },
        { "n%100==1?0:n%100==2?1:n%100==3||n%100==4?2:3", Slovenian },
        { "n%10==1&&n%100!=11?0:n%10>=2&&(n%100<10||n%100>=20)?1:2", Lithuanian },
        { "n%10==1&&n%100!=11?0:n!=0?1:2", Latvian },
        { "n==1?0:n==0||n%100>0&&n%100<20?1:2", Romanian },
        { "n==1?0:n==2?1:n!=8&&n!=11?2:3", Welsh },
        { "n==1||n==11?0:n==2||n==12?1:n>2&&n<20?2:3", ScottishGaelic },
        { "n==1?0:n==0||n%100>1&&n%100<11?1:n%100>10&&n%100<20?2:3", Maltese },
        { "n%10!=1||n%100==11", Icelandic },
    };

    /// <summary>
    /// <c>n != 1</c>: English, German, Danish, Spanish, Italian and many more.
    /// </summary>
    /// <param name="number">The count.</param>
    /// <returns>The plural form index.</returns>
    public static int NotOne(long number)
    {
        return unchecked((ulong)number) != 1UL ? 1 : 0;
    }

    /// <summary>
    /// <c>n &gt; 1</c>: French, Brazilian Portuguese and more.
    /// </summary>
    /// <param name="number">The count.</param>
    /// <returns>The plural form index.</returns>
    public static int French(long number)
    {
        return unchecked((ulong)number) > 1UL ? 1 : 0;
    }

    /// <summary>
    /// <c>0</c>: one form, as Japanese, Chinese, Korean and more.
    /// </summary>
    /// <param name="number">The count.</param>
    /// <returns>The plural form index, always 0.</returns>
    public static int OneForm(long number)
    {
        return 0;
    }

    /// <summary>
    /// <c>n==1 ? 0 : n%10&gt;=2 &amp;&amp; n%10&lt;=4 &amp;&amp; (n%100&lt;10 || n%100&gt;=20) ? 1 : 2</c>: Polish.
    /// </summary>
    /// <param name="number">The count.</param>
    /// <returns>The plural form index.</returns>
    public static int Polish(long number)
    {
        ulong n = unchecked((ulong)number);
        if (n == 1UL)
        {
            return 0;
        }

        ulong n10 = n % 10UL;
        ulong n100 = n % 100UL;
        return n10 >= 2UL && n10 <= 4UL && (n100 < 10UL || n100 >= 20UL) ? 1 : 2;
    }

    /// <summary>
    /// <c>n==1 ? 0 : n%10&gt;=2 &amp;&amp; n%10&lt;=4 &amp;&amp; (n%100&lt;12 || n%100&gt;14) ? 1 : 2</c>: the older Polish formula.
    /// </summary>
    /// <param name="number">The count.</param>
    /// <returns>The plural form index.</returns>
    public static int PolishOld(long number)
    {
        ulong n = unchecked((ulong)number);
        if (n == 1UL)
        {
            return 0;
        }

        ulong n10 = n % 10UL;
        ulong n100 = n % 100UL;
        return n10 >= 2UL && n10 <= 4UL && (n100 < 12UL || n100 > 14UL) ? 1 : 2;
    }

    /// <summary>
    /// <c>n%10==1 &amp;&amp; n%100!=11 ? 0 : n%10&gt;=2 &amp;&amp; n%10&lt;=4 &amp;&amp; (n%100&lt;10 || n%100&gt;=20) ? 1 : 2</c>:
    /// Russian, Ukrainian, Belarusian, Serbian, Croatian, Bosnian.
    /// </summary>
    /// <param name="number">The count.</param>
    /// <returns>The plural form index.</returns>
    public static int Russian(long number)
    {
        ulong n = unchecked((ulong)number);
        ulong n10 = n % 10UL;
        ulong n100 = n % 100UL;
        if (n10 == 1UL && n100 != 11UL)
        {
            return 0;
        }

        return n10 >= 2UL && n10 <= 4UL && (n100 < 10UL || n100 >= 20UL) ? 1 : 2;
    }

    /// <summary>
    /// <c>n%100/10==1 ? 2 : n%10==1 ? 0 : (n+9)%10&gt;3 ? 2 : 1</c>: an older Russian formula, from GNU gettext's tests.
    /// </summary>
    /// <param name="number">The count.</param>
    /// <returns>The plural form index.</returns>
    public static int RussianOld(long number)
    {
        ulong n = unchecked((ulong)number);
        if ((n % 100UL) / 10UL == 1UL)
        {
            return 2;
        }

        if (n % 10UL == 1UL)
        {
            return 0;
        }

        return unchecked(n + 9UL) % 10UL > 3UL ? 2 : 1;
    }

    /// <summary>
    /// <c>(n==1) ? 0 : (n&gt;=2 &amp;&amp; n&lt;=4) ? 1 : 2</c>: Czech, Slovak.
    /// </summary>
    /// <param name="number">The count.</param>
    /// <returns>The plural form index.</returns>
    public static int Czech(long number)
    {
        ulong n = unchecked((ulong)number);
        return n == 1UL ? 0 : n >= 2UL && n <= 4UL ? 1 : 2;
    }

    /// <summary>
    /// <c>n==0 ? 0 : n==1 ? 1 : n==2 ? 2 : n%100&gt;=3 &amp;&amp; n%100&lt;=10 ? 3 : n%100&gt;=11 ? 4 : 5</c>: Arabic.
    /// </summary>
    /// <param name="number">The count.</param>
    /// <returns>The plural form index.</returns>
    public static int Arabic(long number)
    {
        ulong n = unchecked((ulong)number);
        if (n <= 2UL)
        {
            return (int)n;
        }

        ulong n100 = n % 100UL;
        return n100 >= 3UL && n100 <= 10UL ? 3 : n100 >= 11UL ? 4 : 5;
    }

    /// <summary>
    /// <c>n==1 ? 0 : n==2 ? 1 : (n&gt;2 &amp;&amp; n&lt;7) ? 2 : (n&gt;6 &amp;&amp; n&lt;11) ? 3 : 4</c>: Irish.
    /// </summary>
    /// <param name="number">The count.</param>
    /// <returns>The plural form index.</returns>
    public static int Irish(long number)
    {
        ulong n = unchecked((ulong)number);
        return n == 1UL ? 0 : n == 2UL ? 1 : n > 2UL && n < 7UL ? 2 : n > 6UL && n < 11UL ? 3 : 4;
    }

    /// <summary>
    /// <c>n%100==1 ? 0 : n%100==2 ? 1 : n%100==3 || n%100==4 ? 2 : 3</c>: Slovenian.
    /// </summary>
    /// <param name="number">The count.</param>
    /// <returns>The plural form index.</returns>
    public static int Slovenian(long number)
    {
        ulong n100 = unchecked((ulong)number) % 100UL;
        return n100 == 1UL ? 0 : n100 == 2UL ? 1 : n100 == 3UL || n100 == 4UL ? 2 : 3;
    }

    /// <summary>
    /// <c>n%10==1 &amp;&amp; n%100!=11 ? 0 : n%10&gt;=2 &amp;&amp; (n%100&lt;10 || n%100&gt;=20) ? 1 : 2</c>: Lithuanian.
    /// </summary>
    /// <param name="number">The count.</param>
    /// <returns>The plural form index.</returns>
    public static int Lithuanian(long number)
    {
        ulong n = unchecked((ulong)number);
        ulong n10 = n % 10UL;
        ulong n100 = n % 100UL;
        if (n10 == 1UL && n100 != 11UL)
        {
            return 0;
        }

        return n10 >= 2UL && (n100 < 10UL || n100 >= 20UL) ? 1 : 2;
    }

    /// <summary>
    /// <c>n%10==1 &amp;&amp; n%100!=11 ? 0 : n != 0 ? 1 : 2</c>: Latvian.
    /// </summary>
    /// <param name="number">The count.</param>
    /// <returns>The plural form index.</returns>
    public static int Latvian(long number)
    {
        ulong n = unchecked((ulong)number);
        return n % 10UL == 1UL && n % 100UL != 11UL ? 0 : n != 0UL ? 1 : 2;
    }

    /// <summary>
    /// <c>n==1 ? 0 : (n==0 || (n%100 &gt; 0 &amp;&amp; n%100 &lt; 20)) ? 1 : 2</c>: Romanian.
    /// </summary>
    /// <param name="number">The count.</param>
    /// <returns>The plural form index.</returns>
    public static int Romanian(long number)
    {
        ulong n = unchecked((ulong)number);
        if (n == 1UL)
        {
            return 0;
        }

        ulong n100 = n % 100UL;
        return n == 0UL || (n100 > 0UL && n100 < 20UL) ? 1 : 2;
    }

    /// <summary>
    /// <c>(n==1) ? 0 : (n==2) ? 1 : (n != 8 &amp;&amp; n != 11) ? 2 : 3</c>: Welsh.
    /// </summary>
    /// <param name="number">The count.</param>
    /// <returns>The plural form index.</returns>
    public static int Welsh(long number)
    {
        ulong n = unchecked((ulong)number);
        return n == 1UL ? 0 : n == 2UL ? 1 : n != 8UL && n != 11UL ? 2 : 3;
    }

    /// <summary>
    /// <c>(n==1 || n==11) ? 0 : (n==2 || n==12) ? 1 : (n &gt; 2 &amp;&amp; n &lt; 20) ? 2 : 3</c>: Scottish Gaelic.
    /// </summary>
    /// <param name="number">The count.</param>
    /// <returns>The plural form index.</returns>
    public static int ScottishGaelic(long number)
    {
        ulong n = unchecked((ulong)number);
        return n == 1UL || n == 11UL ? 0 : n == 2UL || n == 12UL ? 1 : n > 2UL && n < 20UL ? 2 : 3;
    }

    /// <summary>
    /// <c>n==1 ? 0 : n==0 || (n%100&gt;1 &amp;&amp; n%100&lt;11) ? 1 : (n%100&gt;10 &amp;&amp; n%100&lt;20) ? 2 : 3</c>: Maltese.
    /// </summary>
    /// <param name="number">The count.</param>
    /// <returns>The plural form index.</returns>
    public static int Maltese(long number)
    {
        ulong n = unchecked((ulong)number);
        if (n == 1UL)
        {
            return 0;
        }

        ulong n100 = n % 100UL;
        return n == 0UL || (n100 > 1UL && n100 < 11UL) ? 1 : n100 > 10UL && n100 < 20UL ? 2 : 3;
    }

    /// <summary>
    /// <c>n%10!=1 || n%100==11</c>: Icelandic.
    /// </summary>
    /// <param name="number">The count.</param>
    /// <returns>The plural form index.</returns>
    public static int Icelandic(long number)
    {
        ulong n = unchecked((ulong)number);
        return n % 10UL != 1UL || n % 100UL == 11UL ? 1 : 0;
    }

    /// <summary>
    /// Gets a value indicating whether a canonical text is a built-in formula.
    /// </summary>
    /// <param name="canonicalText">The canonical text (<see cref="PluralFormulaText.Canonical"/>).</param>
    /// <returns><see langword="true"/> when a built-in method evaluates the formula.</returns>
    public static bool Contains(string canonicalText)
    {
        return ByCanonicalText.ContainsKey(canonicalText);
    }
}
