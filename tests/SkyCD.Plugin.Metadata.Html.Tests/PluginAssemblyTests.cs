using SkyCD.SDK.Attributes;
using SkyCD.SDK.Capabilities.Media;
using Xunit;

namespace SkyCD.Plugin.Metadata.Html.Tests;

public sealed class PluginAssemblyTests
{
    [Fact]
    public void AssemblyExposesPluginCapabilities()
    {
        var capability = typeof(HtmlMetadataPlugin);
        Assert.True(typeof(IMetadataGatherer).IsAssignableFrom(capability));
        Assert.Contains(capability.Assembly.GetCustomAttributesData(),
            attribute => attribute.AttributeType == typeof(PluginIdAttribute));
    }
}
