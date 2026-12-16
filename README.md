[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.Metadata.Html?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.Metadata.Html?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Html/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.Metadata.Html/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Html/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.Metadata.Html/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Html/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# HTML Document Metadata

This plugin reads web pages you keep as files (.html and .htm) and records what each page says about itself: title, author, description, keywords, language and text encoding. It also counts the links, images and scripts on the page, stores a short excerpt of the page text, and draws a small preview image of the leading content so pages are recognizable at a glance in your catalog. All reading happens inside SkyCD: the plugin never opens a network connection and never runs a script, so pages downloaded from anywhere are safe to catalog. A page that does not carry a detail gets no value for it, which keeps "the page has none" distinguishable from "the page is missing one".

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "HTML Document Metadata" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.Metadata.Html.<version>.nupkg` from the [releases page](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Html/releases). A `.nupkg` file is a ZIP archive.
2. Extract it and copy the plugin files into a new folder under your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

## Usage

1. Add a folder with saved web pages to your catalog, or scan existing entries that contain .html or .htm files.
2. When SkyCD processes each page, the plugin fills in its details: the Title, Description, Keywords, Author, Generator, Language and DeclaredCharset fields, plus counts of the links, images and scripts, a word count, a character count, whether the page defines a base reference, and a TextExcerpt of up to 4096 characters of the visible page text.
3. Select a page entry to see the recorded fields. The entry's thumbnail is a preview image drawn from the page's leading content: headings in larger text, then body text. It is a reflowed page of text, not a faithful copy of the original layout.
4. If something is wrong with a file, you get a clear error instead of bad data: a binary file named .html is reported as a decode error, and files above 64 MB are rejected before reading. Pages with no readable text still get their counts recorded, with no excerpt and no preview.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Html/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK. This repository builds from the published SkyCD.SDK package, so no local SkyCD checkout is needed; restore requires access to the SkyCD GitHub Packages feed.
- Build and test: `dotnet build src/SkyCD.Plugin.Metadata.Html/SkyCD.Plugin.Metadata.Html.csproj -c Release` and `dotnet test tests/SkyCD.Plugin.Metadata.Html.Tests/SkyCD.Plugin.Metadata.Html.Tests.csproj -c Release`.

## License

[MIT](LICENSE).