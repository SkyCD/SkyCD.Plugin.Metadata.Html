using System.Collections.Generic;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.Html.Exceptions;
using Xunit;
using SkyCD.Plugin.Metadata.Html.Models;
using SkyCD.TestSupport;

namespace SkyCD.Plugin.Metadata.Html.Tests;

public class HtmlMetadataPluginTests
{
    [Fact]
    public void Descriptor_ClaimsHtmlAndAVersionedSchema()
    {
        var descriptor = new HtmlMetadataPlugin().Descriptor;

        Assert.Equal([".html", ".htm"], descriptor.Extensions);
        Assert.Equal(["text/html"], descriptor.ContentTypes);
        Assert.Equal("skycd.html.metadata", descriptor.Schema.Id);
        Assert.Equal(1, descriptor.Schema.Version);
    }

    [Fact]
    public async Task FullDocument_IsPublishedFieldByField()
    {
        var result = await ExtractAsync(HtmlFixtures.Full());

        Assert.Equal("html", Text(result, HtmlSchema.Container));
        Assert.Equal("Quarterly Report", Text(result, HtmlSchema.Title));
        Assert.Equal("Q3 figures", Text(result, HtmlSchema.Description));
        Assert.Equal("finance, report", Text(result, HtmlSchema.Keywords));
        Assert.Equal("Finance Team", Text(result, HtmlSchema.Author));
        Assert.Equal("SkyCD 3.0", Text(result, HtmlSchema.Generator));
        Assert.Equal("en-US", Text(result, HtmlSchema.Language));
        Assert.Equal("utf-8", Text(result, HtmlSchema.DeclaredCharset));
        Assert.True(Boolean(result, HtmlSchema.HasBaseHref));
        Assert.Equal(2L, Integer(result, HtmlSchema.LinkCount));
        Assert.Equal(2L, Integer(result, HtmlSchema.ImageCount));
        Assert.Equal(2L, Integer(result, HtmlSchema.ScriptCount));
        Assert.Equal("Quarterly\nBody text with a link and another.", Text(result, HtmlSchema.TextExcerpt));
        Assert.False(Boolean(result, HtmlSchema.TextExcerptTruncated));
        Assert.Equal(8L, Integer(result, HtmlSchema.WordCount));
        Assert.Equal(44L, Integer(result, HtmlSchema.CharacterCount));
    }

    [Fact]
    public async Task FragmentWithoutHead_OmitsHeadFieldsButCountsStructure()
    {
        var result = await ExtractAsync(HtmlFixtures.Fragment());

        Assert.DoesNotContain(HtmlSchema.Title, result.Keys);
        Assert.DoesNotContain(HtmlSchema.Description, result.Keys);
        Assert.DoesNotContain(HtmlSchema.Language, result.Keys);
        Assert.DoesNotContain(HtmlSchema.DeclaredCharset, result.Keys);
        Assert.False(Boolean(result, HtmlSchema.HasBaseHref));
        Assert.Equal(1L, Integer(result, HtmlSchema.LinkCount));
        Assert.Equal(0L, Integer(result, HtmlSchema.ImageCount));
        Assert.Equal(0L, Integer(result, HtmlSchema.ScriptCount));
        Assert.Equal("Just a fragment with no envelope.", Text(result, HtmlSchema.TextExcerpt));
        Assert.Equal(6L, Integer(result, HtmlSchema.WordCount));
    }

    [Fact]
    public async Task EmptyHead_OmitsHeadFields()
    {
        var result = await ExtractAsync(HtmlFixtures.EmptyHead());

        Assert.DoesNotContain(HtmlSchema.Title, result.Keys);
        Assert.DoesNotContain(HtmlSchema.Language, result.Keys);
        Assert.False(Boolean(result, HtmlSchema.HasBaseHref));
        Assert.Equal("Hi", Text(result, HtmlSchema.TextExcerpt));
        Assert.Equal(1L, Integer(result, HtmlSchema.WordCount));
        Assert.Equal(2L, Integer(result, HtmlSchema.CharacterCount));
    }

    [Fact]
    public async Task Utf8Document_PreservesNonAsciiText()
    {
        var result = await ExtractAsync(HtmlFixtures.Utf8());

        Assert.Equal("H\u00e9llo", Text(result, HtmlSchema.Title));
        Assert.Equal("Caf\u00e9 na\u00efve", Text(result, HtmlSchema.TextExcerpt));
    }

    [Fact]
    public async Task LegacyCharsetDocument_DecodesAndReportsItsDeclaredCharset()
    {
        var result = await ExtractAsync(HtmlFixtures.LegacyCharset());

        Assert.Equal("Caf\u00e9 prices", Text(result, HtmlSchema.Title));
        Assert.Equal("windows-1252", Text(result, HtmlSchema.DeclaredCharset));
        Assert.Contains("na\u00efve rates \u20ac", Text(result, HtmlSchema.TextExcerpt), StringComparison.Ordinal);
    }

    [Fact]
    public async Task MetadataValues_AreBounded()
    {
        var plugin = new HtmlMetadataPlugin(new HtmlPluginOptions(maxMetadataValueCharacters: 5));

        var result = await GatherAsync(plugin, new ByteArrayMetadataStream(HtmlFixtures.Full()), CancellationToken.None);

        Assert.Equal("Quart", Text(result, HtmlSchema.Title));
    }

    [Fact]
    public async Task TextExcerpt_IsCutAtTheBoundAndTruncationIsReported()
    {
        var plugin = new HtmlMetadataPlugin(new HtmlPluginOptions(maxTextExcerptCharacters: 10));
        var source = HtmlFixtures.Full();

        var result = await GatherAsync(plugin, new ByteArrayMetadataStream(source), CancellationToken.None);

        Assert.Equal("Quarterly\n", Text(result, HtmlSchema.TextExcerpt));
        Assert.True(Boolean(result, HtmlSchema.TextExcerptTruncated));
    }

    [Fact]
    public async Task ScriptOnlyDocument_PublishesZeroCountsAndNoExcerpt()
    {
        var source = HtmlFixtures.Text("<html><head><script>var x = 1;</script></head><body><script>y();</script></body></html>");
        var result = await ExtractAsync(source);

        Assert.Equal(0L, Integer(result, HtmlSchema.WordCount));
        Assert.Equal(0L, Integer(result, HtmlSchema.CharacterCount));
        Assert.Equal(0L, Integer(result, HtmlSchema.LinkCount));
        Assert.Equal(2L, Integer(result, HtmlSchema.ScriptCount));
        Assert.DoesNotContain(HtmlSchema.TextExcerpt, result.Keys);
        Assert.DoesNotContain(HtmlSchema.TextExcerptTruncated, result.Keys);
    }

    [Fact]
    public async Task BinarySource_FailsWithADecodeError()
    {
        await Assert.ThrowsAsync<HtmlBinarySourceException>(() => ExtractAsync(HtmlFixtures.WithNullByte()));
    }

    [Fact]
    public async Task EmptySource_FailsWithADecodeError()
    {
        await Assert.ThrowsAsync<HtmlEmptySourceException>(() => ExtractAsync([]));
    }

    [Fact]
    public async Task DeeplyNestedDocument_FailsWithADecodeError()
    {
        await Assert.ThrowsAsync<HtmlDocumentParseException>(() => ExtractAsync(HtmlFixtures.DeeplyNested()));
    }

    [Fact]
    public async Task OversizedSource_IsRejectedBeforeAnyByteIsRead()
    {
        var source = HtmlFixtures.Full();
        var mediaSource = new ByteArrayMetadataStream(source);
        var plugin = new HtmlMetadataPlugin(new HtmlPluginOptions(maxSourceBytes: source.Length - 1));

        await Assert.ThrowsAsync<HtmlSourceTooLargeException>(() => GatherAsync(plugin, mediaSource, CancellationToken.None));

        Assert.Equal(0, mediaSource.ChargedBytes);
    }

    [Fact]
    public async Task CancelledToken_StopsBeforeReadingTheSource()
    {
        var source = HtmlFixtures.Full();
        var mediaSource = new ByteArrayMetadataStream(source);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => GatherAsync(new HtmlMetadataPlugin(), mediaSource, cancelled.Token));

        Assert.Equal(0, mediaSource.ChargedBytes);
    }

    [Fact]
    public async Task EveryReturnedValue_ConformsToTheDeclaredSchema()
    {
        var schema = HtmlSchema.Metadata;
        var result = await ExtractAsync(HtmlFixtures.Full());

        Assert.NotEmpty(result);
        Assert.All(result.Keys, key => Assert.Contains(schema.Fields, field => field.Key == key));
    }

    [Fact]
    public async Task Extraction_LeavesTheSourceBytesUnchanged()
    {
        var source = HtmlFixtures.Full();
        var before = (byte[])source.Clone();

        await ExtractAsync(source);

        Assert.Equal(before, source);
    }

    [Fact]
    public async Task ReadingChargesTheSourceExactlyOnce()
    {
        var source = HtmlFixtures.Full();
        var mediaSource = new ByteArrayMetadataStream(source);

        await GatherAsync(new HtmlMetadataPlugin(), mediaSource, CancellationToken.None);

        Assert.Equal(source.Length, mediaSource.ChargedBytes);
        Assert.True(mediaSource.ReadCount < 16,
            $"A {source.Length} byte document took {mediaSource.ReadCount} host reads.");
    }

    private static Task<Dictionary<string, object>> ExtractAsync(byte[] source) =>
        GatherAsync(new HtmlMetadataPlugin(), new ByteArrayMetadataStream(source), CancellationToken.None);

    internal static async Task<Dictionary<string, object>> GatherAsync(IMetadataGatherer gatherer,
        ByteArrayMetadataStream source, CancellationToken token)
    {
        using (source)
        using (var input = new MetadataGatheringInput("fixture.html", source))
        {
            var properties = new Dictionary<string, object>();
            await gatherer.GatherAsync(MetadataTarget.FilePath("fixture.html"), properties, input, token);
            return properties;
        }
    }

    private static string? Text(Dictionary<string, object> properties, string key) =>
        properties.GetValueOrDefault(key) as string;

    private static long? Integer(Dictionary<string, object> properties, string key) =>
        properties.TryGetValue(key, out var value) ? Convert.ToInt64(value) : null;

    private static bool? Boolean(Dictionary<string, object> properties, string key) =>
        properties.GetValueOrDefault(key) as bool?;
}
