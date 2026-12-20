// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Friend.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace LibFriend;

using Sundew.GetText;

public static class Friend
{
    // Uses the generated CallerArgumentExpressionAttribute and the module initializer of its own Texts, not those of Lib or LibNoPolySharp.
    public static LocalizedPlural Files(int done, int total) => LN($"{done} of {total} file", $"{done} of {total} files", total);

    public static LocalizedPlural Both(int done, int total) => LibNoPolySharp.Counter.Files(done, total);
}
