// --------------------------------------------------------------------------------------------------------------------
// <copyright file="CatalogLoadingException.cs" company="Sundews">
// Copyright (c) Sundews. Portions copyright (c) 2012 Vitaly Zilnik (NGettext) and (c) 2020 perpetualKid (GetText.NET).
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace Sundew.GetText.Loaders;

using System;

/// <summary>
/// The exception that is thrown when a catalog cannot be loaded.
/// </summary>
[Serializable]
public class CatalogLoadingException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CatalogLoadingException"/> class.
    /// </summary>
    public CatalogLoadingException()
        : base()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CatalogLoadingException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public CatalogLoadingException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CatalogLoadingException"/> class with a specified error message and the exception that is the cause of this exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public CatalogLoadingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CatalogLoadingException"/> class for an error at a line of a text file.
    /// </summary>
    /// <param name="message">The message that describes the error, with the line number.</param>
    /// <param name="lineNumber">The line number, from 1.</param>
    /// <param name="innerException">The exception that is the cause of the current exception, or <see langword="null"/>.</param>
    internal CatalogLoadingException(string message, int lineNumber, Exception? innerException)
        : base(message, innerException)
    {
        this.LineNumber = lineNumber;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CatalogLoadingException"/> class with serialized data.
    /// </summary>
    /// <param name="serializationInfo">The object that holds the serialized object data.</param>
    /// <param name="streamingContext">The contextual information about the source or destination.</param>
#pragma warning disable SYSLIB0051 // Kept for binary serialization compatibility.
    protected CatalogLoadingException(System.Runtime.Serialization.SerializationInfo serializationInfo, System.Runtime.Serialization.StreamingContext streamingContext)
        : base(serializationInfo, streamingContext)
    {
    }
#pragma warning restore SYSLIB0051

    /// <summary>
    /// Gets the number of the line of a PO file that is malformed, from 1, or <see langword="null"/> when the error is not at a line.
    /// </summary>
    public int? LineNumber { get; }
}
