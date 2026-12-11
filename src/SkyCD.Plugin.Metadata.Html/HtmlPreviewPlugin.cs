using SkyCD.SDK.Capabilities.Properties;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.Html.Exceptions;
using SkyCD.Plugin.Metadata.Html.Export;
using SkyCD.Plugin.Metadata.Html.Models;
using SkyCD.Plugin.Metadata.Html.Parsing;

namespace SkyCD.Plugin.Metadata.Html;

/// <summary>
/// Renders the document's leading content as a page image and publishes it as <c>image/png</c>.
/// </summary>
public sealed class HtmlPreviewPlugin : IMetadataGatherer
{
    public string SourceId => OutputSchemaId;
    public string DisplayName => "HTML Preview";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) => input.FileName is not null;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    private const string ThumbnailContentType = "image/png";

    /// <summary>Above the text plugin's default, so the HTML page wins the list thumbnail over its excerpt.</summary>
    internal const int PreviewPriority = 10;

    private readonly HtmlPluginOptions options;
    private readonly IHtmlThumbnailRenderer renderer;

    public HtmlPreviewPlugin()
        : this(HtmlPluginOptions.Default, new SkiaHtmlThumbnailRenderer())
    {
    }

    public HtmlPreviewPlugin(HtmlPluginOptions options)
        : this(options, new SkiaHtmlThumbnailRenderer())
    {
    }

    /// <summary>Hosts and tests may supply their own renderer.</summary>
    public HtmlPreviewPlugin(HtmlPluginOptions options, IHtmlThumbnailRenderer renderer)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
    }

    public string OutputSchemaId => HtmlSchema.PreviewSchemaId;
    public int OutputSchemaVersion => HtmlSchema.PreviewSchemaVersion;
    public IReadOnlyList<string> OutputPropertyKeys => HtmlSchema.PreviewPropertyKeys;
    public IReadOnlyDictionary<string, string>? OutputUnits => null;
    public IReadOnlyList<string> SupportedExtensions => HtmlSchema.Extensions;
    public IReadOnlyList<string> SupportedContentTypes => HtmlSchema.ContentTypes;
    public int GatheringPriority => PreviewPriority;
    public bool IsOptIn => false;

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        if (!IsSupported(target, input, properties))
            return MetadataGatheringResult.Skip(SourceId);

        HtmlDocumentData document;
        try
        {
            var text = await HtmlSourceReader
                .ReadTextAsync(input, properties, options.MaxSourceBytes, cancellationToken)
                .ConfigureAwait(false);
            document = HtmlDocumentReader.Read(text, options, cancellationToken);
        }
        catch (HtmlSourceTooLargeException)
        {
            return MetadataGatheringResult.Skip(SourceId);
        }
        catch (HtmlDecodeException)
        {
            return MetadataGatheringResult.Skip(SourceId);
        }

        input.Progress?.Report(new MediaProgress(0.4));

        var lines = document.Lines;
        cancellationToken.ThrowIfCancellationRequested();

        if (lines.Count == 0)
        {
            // An empty or textless document has no page to draw; absence is the honest empty state.
            input.Progress?.Report(new MediaProgress(1));
            return MetadataGatheringResult.Skip(SourceId);
        }

        input.Progress?.Report(new MediaProgress(0.8));

        var png = renderer.IsAvailable
            ? await renderer.RenderAsync(lines, options.MaxThumbnailDimension, cancellationToken).ConfigureAwait(false)
            : null;

        input.Progress?.Report(new MediaProgress(1));

        if (png is null || png.Length == 0)
        {
            return MetadataGatheringResult.Skip(SourceId);
        }

        properties[KnownPropertyKeys.Thumbnail] = new MediaPreviewArtifact(ThumbnailContentType, png);
        return MetadataGatheringResult.Success(SourceId);
    }
}
