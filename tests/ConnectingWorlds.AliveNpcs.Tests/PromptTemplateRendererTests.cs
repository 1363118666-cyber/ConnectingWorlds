using System;
using System.Collections.Generic;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class PromptTemplateRendererTests
{
    [Fact]
    public void Render_ReplacesPlaceholdersCaseInsensitively()
    {
        string? result = PromptTemplateRenderer.Render(
            "Write in {{LANGUAGE}}.",
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["language"] = "Chinese (中文)"
            });

        Assert.Equal("Write in Chinese (中文).", result);
    }

    [Fact]
    public void Render_ReturnsNullWhenAPlaceholderRemains()
    {
        string? result = PromptTemplateRenderer.Render(
            "{{UNKNOWN}}",
            new Dictionary<string, string>());

        Assert.Null(result);
    }

    [Fact]
    public void FindPlaceholders_ReturnsDistinctNamesInFirstSeenOrder()
    {
        IReadOnlyList<string> names = PromptTemplateRenderer.FindPlaceholders(
            "{{LANGUAGE}} {{FACTS}} {{LANGUAGE}}");

        Assert.Equal(new[] { "LANGUAGE", "FACTS" }, names);
    }
}