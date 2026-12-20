// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Program.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Indirect;

using System;

public static class Program
{
    public static int Main()
    {
        Console.WriteLine(App.Status.InProgress + " " + typeof(Sundew.GetText.LocalizationManager).Assembly.GetName().Name);
        return 0;
    }
}
