using SkyCD.SDK.Capabilities.Properties;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkiaSharp;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.Html.Export;
using SkyCD.Plugin.Metadata.Html.Models;
using Xunit;
using SkyCD.TestSupport;

namespace SkyCD.Plugin.Metadata.Html.Tests;

public sealed class HtmlPreviewPluginTests
{
    private const string Document = "<html><head><title>Release Notes</title></head><body><h1>Release Notes</h1><p>Some <em>emphasised</em> body text.</p><h2>Section</h2><ul><li>first item</li><li>second item</li></ul></body></html>";

    [Fact]
    public void Descriptor_ClaimsTheSameSourcesAsMetadata_WithItsOwnPreviewSchema()
    {
        var descriptor = new HtmlPreviewPlugin();

        Assert.Equal(HtmlSchema.Extensions, descriptor.SupportedExtensions);
        Assert.Equal(HtmlSchema.ContentTypes, descriptor.SupportedContentTypes);
        Assert.Equal("skycd.html.preview", descriptor.OutputSchemaId);
        Assert.Equal(2, descriptor.OutputSchemaVersion);
        Assert.Equal(KnownPropertyKeys.Thumbnail, Assert.Single(descriptor.OutputPropertyKeys));

        // The priority is what makes this page the list thumbnail instead of the text plugin's.
        Assert.True(descriptor.GatheringPriority > 0);
    }

    [Fact]
    public async Task HeadingsAndBody_ProduceASingleBoundedPng()
    {
        var source = HtmlFixtures.Text(Document);
        var plugin = new HtmlPreviewPlugin(new HtmlPluginOptions(maxThumbnailDimension: 320));

        var result = await GatherPreviewAsync(plugin, new ByteArrayMetadataStream(source), CancellationToken.None);

        var artifact = Assert.IsType<MediaPreviewArtifact>(result);
        Assert.Equal("image/png", artifact.ContentType);

        var bytes = artifact.Data.ToArray();
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, bytes[..8]);

        using var bitmap = SKBitmap.Decode(bytes);
        Assert.NotNull(bitmap);
        Assert.Equal(320, bitmap.Width);
        Assert.InRange(bitmap.Height, 321, 480);
    }

    [Fact]
    public async Task ZeroLengthSource_ProducesNoArtifact()
    {
        var source = new ByteArrayMetadataStream([]);
        var renderer = new StubRenderer(available: true, image: [0x89, 0x50, 0x4E, 0x47]);

        var result = await GatherPreviewAsync(new HtmlPreviewPlugin(HtmlPluginOptions.Default, renderer), source, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(0, source.ChargedBytes);
        Assert.Equal(0, renderer.CallCount);
    }

    [Fact]
    public async Task DocumentWithNoDrawableBlocks_ProducesNoArtifactRatherThanAnEmptyOne()
    {
        var source = HtmlFixtures.Text("<html><head><script>var x = 1;</script></head><body><script>y();</script></body></html>");
        var renderer = new StubRenderer(available: true, image: [0x89, 0x50, 0x4E, 0x47]);

        var result = await GatherPreviewAsync(new HtmlPreviewPlugin(HtmlPluginOptions.Default, renderer), new ByteArrayMetadataStream(source), CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(0, renderer.CallCount);
    }

    [Fact]
    public async Task WhitespaceOnlyDocument_ProducesNoArtifactRatherThanAnEmptyOne()
    {
        var source = HtmlFixtures.Text("   \n\n\t\n");
        var renderer = new StubRenderer(available: true, image: [0x89, 0x50, 0x4E, 0x47]);

        var result = await GatherPreviewAsync(new HtmlPreviewPlugin(HtmlPluginOptions.Default, renderer), new ByteArrayMetadataStream(source), CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(0, renderer.CallCount);
    }

    [Fact]
    public async Task UnavailableRenderer_ProducesNoArtifact()
    {
        var source = HtmlFixtures.Text(Document);
        var mediaSource = new ByteArrayMetadataStream(source);
        var renderer = new StubRenderer(available: false, image: [0x89, 0x50, 0x4E, 0x47]);

        var result = await GatherPreviewAsync(new HtmlPreviewPlugin(HtmlPluginOptions.Default, renderer), mediaSource, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(0, renderer.CallCount);
        Assert.True(mediaSource.ChargedBytes > 0);
    }

    [Fact]
    public async Task RendererWithoutAnImage_ProducesNoArtifact()
    {
        var source = HtmlFixtures.Text(Document);
        var renderer = new StubRenderer(available: true, image: null);

        var result = await GatherPreviewAsync(new HtmlPreviewPlugin(HtmlPluginOptions.Default, renderer), new ByteArrayMetadataStream(source), CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(1, renderer.CallCount);
    }

    [Fact]
    public async Task RendererReceivesTheParsedLinesAtTheConfiguredDimension()
    {
        var source = HtmlFixtures.Text(Document);
        var renderer = new StubRenderer(available: true, image: [0x89, 0x50, 0x4E, 0x47]);
        var options = new HtmlPluginOptions(maxThumbnailDimension: 256);

        var result = await GatherPreviewAsync(new HtmlPreviewPlugin(options, renderer), new ByteArrayMetadataStream(source), CancellationToken.None);

        Assert.IsType<MediaPreviewArtifact>(result);
        Assert.Equal(1, renderer.CallCount);
        Assert.Equal(256, renderer.MaxDimension);

        var lines = Assert.IsAssignableFrom<IReadOnlyList<HtmlPreviewLine>>(renderer.Lines);
        Assert.Collection(lines,
            line =>
            {
                Assert.True(line.IsHeading);
                Assert.Equal("Release Notes", line.Text);
            },
            line =>
            {
                Assert.False(line.IsHeading);
                Assert.Equal("Some emphasised body text.", line.Text);
            },
            line =>
            {
                Assert.True(line.IsHeading);
                Assert.Equal("Section", line.Text);
            },
            line =>
            {
                Assert.False(line.IsHeading);
                Assert.Contains("first item", line.Text, StringComparison.Ordinal);
                Assert.Contains("second item", line.Text, StringComparison.Ordinal);
            });

        Assert.Equal(4, lines.Count);
    }

    [Fact]
    public async Task OversizedSource_ProducesNoPreviewAndChargesNothing()
    {
        var source = new ByteArrayMetadataStream(HtmlFixtures.Text(Document));
        var renderer = new StubRenderer(available: true, image: [0x89, 0x50, 0x4E, 0x47]);
        var options = new HtmlPluginOptions(maxSourceBytes: 16);

        var result = await GatherPreviewAsync(new HtmlPreviewPlugin(options, renderer), source, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(0, source.ChargedBytes);
        Assert.Equal(0, renderer.CallCount);
    }

    [Fact]
    public async Task CancelledToken_StopsBeforeReadingTheSource()
    {
        var source = new ByteArrayMetadataStream(HtmlFixtures.Text(Document));
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => GatherPreviewAsync(new HtmlPreviewPlugin(), source, cancelled.Token));

        Assert.Equal(0, source.ChargedBytes);
    }

    [Fact]
    public void NullRenderer_IsRejectedAtConstruction()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new HtmlPreviewPlugin(HtmlPluginOptions.Default, null!));
    }

    private static async Task<MediaPreviewArtifact?> GatherPreviewAsync(HtmlPreviewPlugin plugin,
        ByteArrayMetadataStream source, CancellationToken token)
    {
        var properties = await HtmlMetadataPluginTests.GatherAsync(plugin, source, token);
        return properties.GetValueOrDefault(KnownPropertyKeys.Thumbnail) as MediaPreviewArtifact;
    }

    private sealed class StubRenderer(bool available, byte[]? image) : IHtmlThumbnailRenderer
    {
        public bool IsAvailable => available;

        public int CallCount { get; private set; }

        public IReadOnlyList<HtmlPreviewLine>? Lines { get; private set; }

        public int MaxDimension { get; private set; }

        public Task<byte[]?> RenderAsync(
            IReadOnlyList<HtmlPreviewLine> lines,
            int maxDimension,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CallCount++;
            Lines = lines;
            MaxDimension = maxDimension;
            return Task.FromResult(image);
        }
    }
}
