using System;

namespace SkyCD.Plugin.Metadata.Html.Exceptions;

public sealed class HtmlInvalidUtf16Exception(Exception innerException)
    : HtmlDecodeException("the source is not valid UTF-16 text", innerException);
