// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WpfXaml.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Wpf.Tests.Infrastructure;

using System.Threading.Tasks;
using System.Windows.Markup;
using System.Windows.Threading;

/// <summary>
/// Loads XAML text with sgt mapped, as XAML written in a file sees it, and pumps the dispatcher.
/// </summary>
public static class WpfXaml
{
    public const string Sgt = "https://github.com/sundews/Sundew.GetText";

    /// <summary>
    /// Parses XAML with the presentation namespace as default and the x, sgt and local prefixes.
    /// </summary>
    /// <typeparam name="T">The root type.</typeparam>
    /// <param name="xaml">The XAML.</param>
    /// <returns>The root.</returns>
    public static T Parse<T>(string xaml)
        where T : class
    {
        var context = new ParserContext();
        context.XmlnsDictionary.Add(string.Empty, "http://schemas.microsoft.com/winfx/2006/xaml/presentation");
        context.XmlnsDictionary.Add("x", "http://schemas.microsoft.com/winfx/2006/xaml");
        context.XmlnsDictionary.Add("sgt", Sgt);
        context.XmlnsDictionary.Add("local", "clr-namespace:Sundew.GetText.Wpf.Tests.Infrastructure;assembly=Sundew.GetText.Wpf.Tests");
        return (T)XamlReader.Parse(xaml, context);
    }

    /// <summary>
    /// Lets posted work run: the test's synchronization context (TUnit's, not the Dispatcher's), then the Dispatcher's bindings.
    /// </summary>
    /// <returns>A task.</returns>
    public static async Task Pump()
    {
        await Task.Yield();
        Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.Background);
        await Task.Yield();
        Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.Background);
    }
}
