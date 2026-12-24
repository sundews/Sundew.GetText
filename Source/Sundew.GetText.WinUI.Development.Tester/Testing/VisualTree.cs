// --------------------------------------------------------------------------------------------------------------------
// <copyright file="VisualTree.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.WinUI.Development.Tester.Testing;

using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

public static class VisualTree
{
    /// <summary>
    /// Gets the direct children of an element, such as the rows in the panel of a list.
    /// </summary>
    /// <param name="parent">The parent.</param>
    /// <returns>The children.</returns>
    public static IReadOnlyList<DependencyObject> Children(DependencyObject parent)
    {
        return Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(parent)).Select(index => VisualTreeHelper.GetChild(parent, index)).ToList();
    }

    public static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            yield return child;
            foreach (var descendant in Descendants(child))
            {
                yield return descendant;
            }
        }
    }

    public static IReadOnlyList<TextBlock> Tagged(DependencyObject root, string tag)
    {
        return Descendants(root).OfType<TextBlock>().Where(x => x.Tag as string == tag).ToList();
    }

    /// <summary>
    /// Gets the texts of the text blocks with a tag, joined with '|', or a description when fewer than expected are realized.
    /// </summary>
    /// <param name="root">The root.</param>
    /// <param name="tag">The tag.</param>
    /// <param name="expectedCount">The number of text blocks expected.</param>
    /// <returns>The texts.</returns>
    public static string TaggedTexts(DependencyObject root, string tag, int expectedCount)
    {
        var texts = Tagged(root, tag);
        return texts.Count == expectedCount ? string.Join("|", texts.Select(x => x.Text)) : $"<{texts.Count} '{tag}' text blocks, expected {expectedCount}>";
    }
}
