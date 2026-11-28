# HTML Document Metadata for SkyCD

Read page titles, language, and metadata, then index an excerpt and show a text-based thumbnail.

## Install and use

In SkyCD 3, open **Options → Plugins → Browse**, search for **HTML Document Metadata**, and install the plugin. Restart SkyCD to load it.

## Supported formats

[HTML (.html and .htm)](https://html.spec.whatwg.org/).

## Run the tests

Use the .NET 10 SDK and read access to the SkyCD GitHub Packages NuGet source.

    dotnet test tests/SkyCD.Plugin.Metadata.Html.Tests/SkyCD.Plugin.Metadata.Html.Tests.csproj -c Release

## License

[MIT](LICENSE). The [original SkyCD notice](NOTICE-SkyCD-BSD-2-Clause.txt) accompanies the extracted code.
