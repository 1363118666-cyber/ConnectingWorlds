using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class NewsPromptPolicyTests
{
    [Theory]
    [InlineData(1, "Write 3 to 5 short sentences.")]
    [InlineData(2, "Write 3 to 5 short sentences.")]
    [InlineData(3, "Write 4 to 6 short sentences.")]
    [InlineData(4, "Write 5 to 7 short sentences.")]
    [InlineData(5, "Write 5 to 7 short sentences.")]
    public void LengthInstruction_KeepsNewsShortAndSpoken(int importance, string expected)
    {
        string actual = NewsPromptPolicy.GetLengthInstruction(importance);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void BriefLayoutUsesOneOrTwoSentences()
    {
        Assert.Equal(
            "Write 1 to 2 short sentences.",
            NewsPromptPolicy.GetLengthInstruction(importance: 2, NewsLayout.Brief));
    }}
