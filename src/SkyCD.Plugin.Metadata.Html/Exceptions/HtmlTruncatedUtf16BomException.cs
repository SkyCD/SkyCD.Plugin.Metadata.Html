namespace SkyCD.Plugin.Metadata.Html.Exceptions;

public sealed class HtmlTruncatedUtf16BomException()
    : HtmlDecodeException("the source has a truncated UTF-16 byte-order mark");
