using System;
using System.Collections.Generic;
using System.IO;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class WorldTravelPersistenceTests
{
    [Fact]
    public void SaveData_RoundTripsOrdersAndActiveSession()
    {
        var data = new WorldTravelSaveData
        {
            Orders = new List<TravelOrder>
            {
                new()
                {
                    OrderId = "order-1",
                    DestinationId = "dest-1",
                    DestinationNameSnapshot = "Desert",
                    DepartureDay = 10,
                    DepartureTime = 1000,
                    PricePaid = 750,
                    Status = TravelOrderStatus.Active,
                    CompanionNpcNames = new List<string> { "Abigail", "Sebastian" }
                }
            },
            ActiveSession = new TravelSession
            {
                OrderId = "order-1",
                DestinationId = "dest-1",
                StartedDay = 10,
                StartedTime = 1000,
                CompanionNpcNames = new List<string> { "Abigail", "Sebastian" }
            }
        };

        string json = WorldTravelJson.Serialize(data);
        WorldTravelSaveData? copy = WorldTravelJson.Deserialize<WorldTravelSaveData>(json);

        Assert.NotNull(copy);
        Assert.Equal(1, copy!.SchemaVersion);
        Assert.Single(copy.Orders);
        Assert.Equal("order-1", copy.Orders[0].OrderId);
        Assert.NotNull(copy.ActiveSession);
        Assert.Equal("dest-1", copy.ActiveSession!.DestinationId);
    }

    [Fact]
    public void SaveData_NormalizeDropsDuplicateAndBlankOrders()
    {
        var data = new WorldTravelSaveData
        {
            Orders = new List<TravelOrder>
            {
                new() { OrderId = "", Status = TravelOrderStatus.Scheduled },
                new() { OrderId = "order-1", Status = TravelOrderStatus.Scheduled },
                new() { OrderId = "ORDER-1", Status = TravelOrderStatus.Scheduled }
            }
        };

        data.Normalize();

        TravelOrder order = Assert.Single(data.Orders);
        Assert.Equal("order-1", order.OrderId);
    }

    [Fact]
    public void SaveData_NormalizeHandlesExplicitNullCompanionFields()
    {
        var data = new WorldTravelSaveData
        {
            Orders = new List<TravelOrder>
            {
                new()
                {
                    OrderId = "order-1",
                    CompanionNpcNames = new List<string> { "Abigail" },
                    Companions = new List<TravelCompanionState>
                    {
                        null!,
                        new() { NpcName = "Abigail", MemoryId = null! }
                    }
                }
            }
        };

        data.Normalize();

        TravelCompanionState companion = Assert.Single(data.Orders[0].Companions);
        Assert.Equal("Abigail", companion.NpcName);
        Assert.Equal("world_travel.trip.order-1.Abigail", companion.MemoryId);
    }

    [Fact]
    public void DestinationStore_RoundTripsAndRejectsCorruptFile()
    {
        string dir = Path.Combine(Path.GetTempPath(), "cw-world-travel-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "destinations.json");
        try
        {
            var store = new GlobalDestinationStore(path);
            var catalog = new WorldTravelDestinationCatalog
            {
                Destinations = new List<TravelDestination>
                {
                    new()
                    {
                        DestinationId = "dest-1",
                        DisplayName = "Desert",
                        LocationUniqueName = "Desert",
                        TileX = 20,
                        TileY = 15,
                        TicketPrice = 1000,
                        IsConfirmed = true
                    }
                }
            };

            Assert.True(store.Save(catalog, out string saveError), saveError);
            var loaded = new GlobalDestinationStore(path);
            Assert.True(loaded.Load(out string loadError), loadError);
            Assert.Single(loaded.Catalog.Destinations);

            File.WriteAllText(path, "{ broken", System.Text.Encoding.UTF8);
            var corrupt = new GlobalDestinationStore(path);
            Assert.False(corrupt.Load(out _));
            Assert.Empty(corrupt.Catalog.Destinations);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
    [Fact]
    public void SaveData_OldCompletedOrderDefaultsReturnMemoryFields()
    {
        const string json = @"
        {
          ""SchemaVersion"": 1,
          ""Orders"": [
            {
              ""OrderId"": ""old-order"",
              ""DestinationId"": ""dest-1"",
              ""Status"": ""Completed"",
              ""CompanionNpcNames"": [ ""Abigail"" ],
              ""Companions"": [
                { ""NpcName"": ""Abigail"", ""MemoryId"": ""world_travel.trip.old-order.Abigail"" }
              ]
            }
          ],
          ""ActiveSession"": null
        }";

        WorldTravelSaveData? data = WorldTravelJson.Deserialize<WorldTravelSaveData>(json);

        Assert.NotNull(data);
        data!.Normalize();
        Assert.Equal(0, data.Orders[0].CompletedTotalDay);
        Assert.False(data.Orders[0].Companions[0].ReturnedTripMemoryInjected);
    }
}
