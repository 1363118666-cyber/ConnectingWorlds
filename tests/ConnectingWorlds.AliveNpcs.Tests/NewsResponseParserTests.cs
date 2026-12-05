using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class NewsResponseParserTests
{
    [Fact]
    public void Parse_ReadsHeadlineAndBodyFromJson()
    {
        NewsResponse? result = NewsResponseParser.Parse(
            "{\"headline\":\"姜岛餐饮临时降价\",\"body\":\"我正站在度假村后厨门口。\"}");

        Assert.NotNull(result);
        Assert.Equal("姜岛餐饮临时降价", result!.Headline);
        Assert.Equal("我正站在度假村后厨门口。", result.Body);
    }

    [Fact]
    public void Parse_AcceptsJsonInsideCodeFence()
    {
        NewsResponse? result = NewsResponseParser.Parse(
            "```json\n{\"headline\":\"港口连夜卸货\",\"body\":\"渔民挤满了码头。\"}\n```");

        Assert.NotNull(result);
        Assert.Equal("港口连夜卸货", result!.Headline);
        Assert.Equal("渔民挤满了码头。", result.Body);
    }

    [Fact]
    public void Parse_ReturnsNullForPlainText()
    {
        NewsResponse? result = NewsResponseParser.Parse("今天没有 JSON，只有一段正文。");

        Assert.Null(result);
    }
}
