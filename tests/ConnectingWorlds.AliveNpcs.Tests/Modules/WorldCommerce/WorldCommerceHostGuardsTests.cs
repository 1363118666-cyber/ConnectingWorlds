using System;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class WorldCommerceHostGuardsTests
{
    [Fact]
    public void IsNpcAvailable_ReturnsFalseWhenHostInventoryThrows()
    {
        bool available = WorldCommerceHostGuards.IsNpcAvailable(
            "Haley",
            _ => false,
            () => throw new InvalidOperationException("host failure"));

        Assert.False(available);
    }

    [Fact]
    public void IsNpcAvailable_RequiresEnabledNpcPresentInTheHostList()
    {
        Assert.False(WorldCommerceHostGuards.IsNpcAvailable(
            "Haley",
            _ => true,
            () => new[] { "Haley" }));
        Assert.False(WorldCommerceHostGuards.IsNpcAvailable(
            "Haley",
            _ => false,
            () => new[] { "Abigail" }));
        Assert.True(WorldCommerceHostGuards.IsNpcAvailable(
            "Haley",
            _ => false,
            () => new[] { "haley" }));
    }
}