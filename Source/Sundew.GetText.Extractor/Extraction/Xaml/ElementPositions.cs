// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ElementPositions.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor.Extraction.Xaml;

using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

/// <summary>
/// Finds the element a scanner's line and column belong to: the last element that starts at or before it, which is the element of an
/// attribute or the extension element itself.
/// </summary>
internal sealed class ElementPositions
{
    private readonly List<(int Line, int Column, XElement Element)> elements;

    private ElementPositions(List<(int Line, int Column, XElement Element)> elements)
    {
        this.elements = elements;
    }

    /// <summary>
    /// Creates the positions of a document loaded with line information.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The positions.</returns>
    public static ElementPositions Create(XDocument document)
    {
        var elements = document.Descendants()
            .Select(x => (IXmlLineInfo)x)
            .Where(x => x.HasLineInfo())
            .Select(x => (x.LineNumber, x.LinePosition, (XElement)x))
            .ToList();
        return new ElementPositions(elements);
    }

    /// <summary>
    /// Finds the element of a position.
    /// </summary>
    /// <param name="line">The 1-based line.</param>
    /// <param name="column">The 1-based column.</param>
    /// <returns>The element, or <see langword="null"/>.</returns>
    public XElement? Find(int line, int column)
    {
        var low = 0;
        var high = this.elements.Count - 1;
        XElement? found = null;
        while (low <= high)
        {
            var middle = (low + high) / 2;
            var (elementLine, elementColumn, element) = this.elements[middle];

            // XLinq reports the column of the name, one after '<'.
            if (elementLine < line || (elementLine == line && elementColumn - 1 <= column))
            {
                found = element;
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return found;
    }
}
