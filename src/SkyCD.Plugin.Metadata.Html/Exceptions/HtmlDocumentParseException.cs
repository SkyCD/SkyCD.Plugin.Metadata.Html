using System;

namespace SkyCD.Plugin.Metadata.Html.Exceptions;

public sealed class HtmlDocumentParseException(Exception innerException)
    : HtmlDecodeException("the document structure could not be parsed", innerException);
