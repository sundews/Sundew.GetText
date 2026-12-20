// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Greeting.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Lib
{
    using Sundew.GetText;

    public static class Greeting
    {
        public static string Get() => L("Hello from the library");

        // Decision 3: the hole written like the count follows Count; the compiler fills in the count's text through PolySharp's attribute.
        public static LocalizedPlural Files(int done, int total) => LN($"{done} of {total} file", $"{done} of {total} files", total);
    }
}
