using System;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

internal sealed class GameTravelWorldService : ITravelWorldPort
{
    private readonly IMonitor monitor;

    public GameTravelWorldService(IMonitor monitor)
    {
        this.monitor = monitor;
    }

    public bool CanWarpTo(TravelDestination destination, out string error)
    {
        error = "";
        GameLocation? location = Game1.getLocationFromName(destination.LocationUniqueName);
        if (location is null)
        {
            error = $"Destination location not found: {destination.LocationUniqueName}";
            return false;
        }

        var tile = new Vector2(destination.TileX, destination.TileY);
        if (!location.isTileOnMap(tile)
            || !location.isTilePassable(tile)
            || location.isWaterTile(destination.TileX, destination.TileY))
        {
            error = $"Destination tile is not standable: {destination.LocationUniqueName} {destination.TileX},{destination.TileY}";
            return false;
        }

        return true;
    }

    public bool IsPlayerAt(TravelDestination destination)
    {
        return Game1.currentLocation is not null
            && string.Equals(
                Game1.currentLocation.NameOrUniqueName,
                destination.LocationUniqueName,
                StringComparison.Ordinal);
    }

    public bool WarpPlayer(TravelDestination destination, out string error)
    {
        if (!this.CanWarpTo(destination, out error))
            return false;

        try
        {
            GameLocation location = Game1.getLocationFromName(destination.LocationUniqueName)!;
            Game1.warpFarmer(location.NameOrUniqueName, destination.TileX, destination.TileY,
                Math.Clamp(destination.FacingDirection, 0, 3));
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            this.monitor.Log($"Could not warp the player to the travel destination: {ex.Message}", LogLevel.Error);
            return false;
        }
    }

    public bool WarpPlayerHome(out string error)
    {
        error = "";
        try
        {
            GameLocation? home = Game1.getLocationFromName("FarmHouse");
            if (home is not FarmHouse farmHouse)
            {
                error = "FarmHouse location is unavailable.";
                return false;
            }

            Point door = farmHouse.getFrontDoorSpot();
            Game1.warpFarmer(home.NameOrUniqueName, door.X, door.Y, 2);
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            this.monitor.Log($"Could not warp the player home: {ex.Message}", LogLevel.Error);
            return false;
        }
    }
}