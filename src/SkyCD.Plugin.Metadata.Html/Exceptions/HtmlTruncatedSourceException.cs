using System;

namespace SkyCD.Plugin.Metadata.Html.Exceptions;

public sealed class HtmlTruncatedSourceException(Exception innerException)
    : HtmlDecodeException("the source ended before its reported length", innerException);
