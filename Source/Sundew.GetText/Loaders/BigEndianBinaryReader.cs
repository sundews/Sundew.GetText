// --------------------------------------------------------------------------------------------------------------------
// <copyright file="BigEndianBinaryReader.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Loaders;

using System.Buffers.Binary;
using System.IO;
using System.Text;

/// <summary>
/// Reads the integers of a big endian MO file.
/// </summary>
/// <remarks>
/// A MO file holds only 32-bit integers and bytes, so only <see cref="ReadInt32"/> is overridden: the other numbers are still read as little endian.
/// </remarks>
internal sealed class BigEndianBinaryReader : BinaryReader
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BigEndianBinaryReader"/> class.
    /// </summary>
    /// <param name="input">The input stream.</param>
    /// <param name="encoding">The character encoding to use.</param>
    /// <param name="leaveOpen"><see langword="true"/> to leave the stream open after the reader is disposed; otherwise, <see langword="false"/>.</param>
    public BigEndianBinaryReader(Stream input, Encoding encoding, bool leaveOpen)
        : base(input, encoding, leaveOpen)
    {
    }

    /// <summary>
    /// Reads a 4-byte big endian integer and advances the stream by four bytes.
    /// </summary>
    /// <returns>The integer.</returns>
    public override int ReadInt32()
    {
        return BinaryPrimitives.ReverseEndianness(base.ReadInt32());
    }
}
