using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.Html.Exceptions;
using SkyCD.Plugin.Metadata.Html.Models;
using SkyCD.Plugin.Metadata.Html.Parsing;

namespace SkyCD.Plugin.Metadata.Html;

/// <summary>
/// Extracts head fields, structure counts and a bounded text excerpt from an HTML document.
/// </summary>
/// <remarks>
/// The source is never modified and external references are never followed: the plugin holds bytes rather
/// than a path, the document is parsed from memory with an untrusted conversion profile, and links become
/// counts and labels instead of fetches. Nothing in the document is executed. Metadata the document does
/// not carry is omitted rather than published as an empty string, so "unknown" stays distinguishable from
/// "none". A binary file that happens to end in <c>.html</c> is reported as a decode error.
/// </remarks>
public sealed class HtmlMetadataPlugin : IMetadataGatherer
{
    public string SourceId => OutputSchemaId;
    public string DisplayName => "Html Metadata";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) => input.FileName is not null;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    private readonly HtmlPluginOptions options;

    public HtmlMetadataPlugin()
        : this(HtmlPluginOptions.Default)
    {
    }

    public HtmlMetadataPlugin(HtmlPluginOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public string OutputSchemaId => HtmlSchema.MetadataSchemaId;
    public int OutputSchemaVersion => HtmlSchema.MetadataSchemaVersion;
    public IReadOnlyList<string> OutputPropertyKeys => HtmlSchema.MetadataPropertyKeys;
    public IReadOnlyDictionary<string, string>? OutputUnits => null;
    public IReadOnlyList<string> SupportedExtensions => HtmlSchema.Extensions;
    public IReadOnlyList<string> SupportedContentTypes => HtmlSchema.ContentTypes;
    public int GatheringPriority => 0;
    public bool IsOptIn => false;

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        if (!IsSupported(target, input, properties))
            return MetadataGatheringResult.Skip(SourceId);

        var text = await HtmlSourceReader
            .ReadTextAsync(input, properties, options.MaxSourceBytes, cancellationToken)
            .ConfigureAwait(false);

        input.Progress?.Report(new MediaProgress(0.4));

        var document = HtmlDocumentReader.Read(text, options, cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();
        input.Progress?.Report(new MediaProgress(0.7));

        properties[HtmlSchema.Container] = "html";
        properties[HtmlSchema.HasBaseHref] = document.HasBaseHref;
        properties[HtmlSchema.LinkCount] = document.LinkCount;
        properties[HtmlSchema.ImageCount] = document.ImageCount;
        properties[HtmlSchema.ScriptCount] = document.ScriptCount;
        properties[HtmlSchema.WordCount] = CountWords(document.Text);
        properties[HtmlSchema.CharacterCount] = document.Text.Length;

        AddText(properties, HtmlSchema.Title, document.Title);
        AddText(properties, HtmlSchema.Description, document.Description);
        AddText(properties, HtmlSchema.Keywords, document.Keywords);
        AddText(properties, HtmlSchema.Author, document.Author);
        AddText(properties, HtmlSchema.Generator, document.Generator);
        AddText(properties, HtmlSchema.Language, document.Language);
        AddText(properties, HtmlSchema.DeclaredCharset, document.DeclaredCharset);

        AddTextExcerpt(properties, document.Text, cancellationToken);

        input.Progress?.Report(new MediaProgress(1));
        return MetadataGatheringResult.Success(SourceId);
    }

    private static int CountWords(string text)
    {
        var count = 0;
        var inWord = false;
        foreach (var ch in text)
        {
            if (char.IsWhiteSpace(ch))
            {
                inWord = false;
            }
            else if (!inWord)
            {
                count++;
                inWord = true;
            }
        }

        return count;
    }

    private void AddTextExcerpt(IDictionary<string, object> properties, string text, CancellationToken cancellationToken)
    {
        if (text.Length == 0)
        {
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var truncated = text.Length > options.MaxTextExcerptCharacters;
        var length = truncated ? options.MaxTextExcerptCharacters : text.Length;
        if (truncated && char.IsHighSurrogate(text[length - 1]))
        {
            // Do not split a surrogate pair; a lone surrogate is not a valid stored string.
            length--;
        }

        var excerpt = text[..length];
        if (excerpt.Length == 0)
        {
            return;
        }

        properties[HtmlSchema.TextExcerpt] = excerpt;
        properties[HtmlSchema.TextExcerptTruncated] = truncated;
    }

    private void AddText(IDictionary<string, object> properties, string key, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var value = text.Trim();
        if (value.Length > options.MaxMetadataValueCharacters)
        {
            value = value[..options.MaxMetadataValueCharacters];
        }

        properties[key] = value;
    }
}
