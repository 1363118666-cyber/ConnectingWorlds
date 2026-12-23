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

    [Fact]
    public void PlaceSelectionHotkeyDefaultsToD6()
    {
        var config = new ModConfig();
        Assert.Equal("D6", config.SelectPlaceAreaKey);
    }

    [Fact]
    public void TravelHotkeysDefaultToD4AndD5()
    {
        var config = new ModConfig();
        Assert.Equal("D4", config.RecordTravelDestinationKey);
        Assert.Equal("D5", config.ReturnTravelDestinationKey);
    }
}