using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class WorldCommerceKeywordParserTests
{
    [Fact]
    public void Parse_AcceptsAsciiAndChineseSeparators()
    {
        var keywords = WorldCommerceKeywordParser.Parse("相机，老莫; M2、camera\nfilm；胶卷");

        Assert.Equal(new[] { "相机", "老莫", "M2", "camera", "film", "胶卷" }, keywords);
    }

    [Fact]
    public void Merge_AddsMissingCustomNameAndKeepsOrder()
    {
        var keywords = WorldCommerceKeywordParser.Merge(
            new[] { "相机", "M2", "camera" },
            "老莫相机");

        Assert.Equal(new[] { "相机", "M2", "camera", "老莫相机" }, keywords);
    }

    [Fact]
    public void Merge_DoesNotDuplicateExistingNameIgnoringCase()
    {
        var keywords = WorldCommerceKeywordParser.Merge(
            new[] { "Camera", "M2" },
            "camera");

        Assert.Equal(new[] { "Camera", "M2" }, keywords);
    }
}