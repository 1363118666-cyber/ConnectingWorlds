using ConnectingWorlds.AliveNpcs.Core.Config;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class CoreConfigTests
{
    [Fact]
    public void DebugCommandsAreEnabledByDefault()
    {
        var config = new ModConfig();
        Assert.True(config.EnableDebugCommands);
    }
}