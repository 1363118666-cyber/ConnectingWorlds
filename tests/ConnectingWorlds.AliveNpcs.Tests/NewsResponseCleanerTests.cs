using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class NewsResponseCleanerTests
{
    [Theory]
    [InlineData("Título: Notícia de Zuzu", "Notícia de Zuzu")]
    [InlineData("titulo: Notícia de Zuzu", "Notícia de Zuzu")]
    [InlineData("Manchete: Notícia de Zuzu", "Notícia de Zuzu")]
    [InlineData("Corpo: O sinal chegou.", "O sinal chegou.")]
    [InlineData("Texto: O sinal chegou.", "O sinal chegou.")]
    public void Clean_RemovesPortugueseFieldLabels(string input, string expected)
    {
        Assert.Equal(expected, NewsResponseCleaner.Clean(input));
    }
}