using System;

namespace SkyCD.Plugin.Metadata.Html.Exceptions;

/// <summary>
/// Exception thrown when a source claims to be HTML but cannot be decoded or parsed.
/// </summary>
public abstract class HtmlDecodeException : Exception
{
    private const string PredefinedMessage = "The HTML document could not be read.";

    protected HtmlDecodeException()
        : base(PredefinedMessage)
    {
    }

    protected HtmlDecodeException(string details)
        : base($"{PredefinedMessage} Details: {details}")
    {
    }

    protected HtmlDecodeException(string details, Exception innerException)
        : base($"{PredefinedMessage} Details: {details}", innerException)
    {
    }
}
