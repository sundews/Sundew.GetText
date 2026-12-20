// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SgxInputException.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Extractor;

using System;

/// <summary>
/// An input sgx cannot use: a missing or unreadable file, or a bad option value; sgx exits with 2.
/// </summary>
internal sealed class SgxInputException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SgxInputException"/> class.
    /// </summary>
    /// <param name="message">The message.</param>
    public SgxInputException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SgxInputException"/> class.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The cause.</param>
    public SgxInputException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
