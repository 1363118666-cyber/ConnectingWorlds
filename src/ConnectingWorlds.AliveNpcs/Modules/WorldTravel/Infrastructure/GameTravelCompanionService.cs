using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Pathfinding;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

internal sealed class GameTravelCompanionService : ITravelCompanionPort
{
    private const int FollowDistanceTiles = 4;
    private const int RepathTicks = 30;

    private readonly IMonitor monitor;
    private readonly Func<string, bool>? isNpcEnabled;
    private readonly List<string> activeCompanions = new();

    public GameTravelCompanionService(IMonitor monitor, Func<string, bool>? isNpcEnabled = null)
    {
        this.monitor = monitor;
        this.isNpcEnabled = isNpcEnabled;
    }

    public bool AreAvailable(IReadOnlyList<string> names, out string error)
    {
        error = "";
        foreach (string name in TravelRules.NormalizeCompanions(names))
        {
            NPC? npc = this.FindNpc(name);
            bool disabled = this.isNpcEnabled is not null && !this.isNpcEnabled(name);
            if (!TravelCompanionEligibility.IsEligible(npc is not null, disabled))
            {
                error = $"Companion not available: {name}";
                return false;
            }
        }
        return true;
    }

    public bool Attach(IReadOnlyList<string> names, out string error)
    {
        List<string> normalized = TravelRules.NormalizeCompanions(names).ToList();
        if (!this.AreAvailable(normalized, out error))
            return false;

        var npcs = new List<NPC>();
        foreach (string name in normalized)
        {
            NPC? npc = this.FindNpc(name);
            if (npc is null)
            {
                error = $"Companion not found: {name}";
                return false;
            }
            npcs.Add(npc);
        }

        foreach (NPC npc in npcs)
        {
            this.TakeFromSchedule(npc);
            if (!this.TryWarpNearPlayer(npc))
            {
                this.DetachAndRestore(normalized);
                error = $"Could not place companion beside the player: {npc.Name}";
                return false;
            }
        }

        this.activeCompanions.Clear();
        this.activeCompanions.AddRange(normalized);
        return true;
    }

    public void DetachAndRestore(IReadOnlyList<string> names)
    {
        foreach (string name in TravelRules.NormalizeCompanions(names))
        {
            NPC? npc = this.FindNpc(name);
            if (npc is not null)
                this.RestoreSchedule(npc);
        }
        this.activeCompanions.Clear();
    }

    public void Tick()
    {
        if (this.activeCompanions.Count == 0 || !Context.IsWorldReady || Game1.player is null || Game1.currentLocation is null)
            return;
        if (Game1.ticks % RepathTicks != 0)
            return;

        foreach (string name in this.activeCompanions.ToList())
        {
            NPC? npc = this.FindNpc(name);
            if (npc is null)
            {
                this.monitor.Log($"World Travel companion disappeared: {name}", LogLevel.Warn);
                continue;
            }

            if (!ReferenceEquals(npc.currentLocation, Game1.currentLocation))
            {
                this.TryWarpNearPlayer(npc);
                continue;
            }

            if (Vector2.Distance(npc.Tile, Game1.player.Tile) > FollowDistanceTiles)
                this.TryStartPath(npc);
        }
    }

    public void OnPlayerWarped()
    {
        if (this.activeCompanions.Count == 0 || Game1.player is null || Game1.currentLocation is null)
            return;
        foreach (string name in this.activeCompanions.ToList())
        {
            NPC? npc = this.FindNpc(name);
            if (npc is not null && !ReferenceEquals(npc.currentLocation, Game1.currentLocation))
                this.TryWarpNearPlayer(npc);
        }
    }

    public void Clear() => this.activeCompanions.Clear();

    private void TakeFromSchedule(NPC npc)
    {
        npc.ignoreScheduleToday = true;
        npc.queuedSchedulePaths.Clear();
        npc.controller = null;
        npc.temporaryController = null;
        npc.Halt();
    }

    private void RestoreSchedule(NPC npc)
    {
        try
        {
            npc.controller = null;
            npc.temporaryController = null;
            npc.Halt();
            npc.ignoreScheduleToday = false;

            if (npc.TryLoadSchedule())
            {
                PlaceAtCurrentEntry(npc, Game1.timeOfDay);
                npc.checkSchedule(Game1.timeOfDay);
                this.monitor.Log($"{npc.Name} restored to the current schedule.", LogLevel.Trace);
                return;
            }

            npc.ClearSchedule();
            GameLocation? home = Game1.getLocationFromName(npc.DefaultMap);
            if (home is not null)
                Game1.warpCharacter(npc, home, new Vector2((int)(npc.DefaultPosition.X / 64), (int)(npc.DefaultPosition.Y / 64)));
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not restore {npc.Name}'s schedule: {ex.Message}", LogLevel.Warn);
        }
    }

    private static void PlaceAtCurrentEntry(NPC npc, int time)
    {
        if (npc.ignoreScheduleToday || npc.Schedule is null)
            return;

        int key = -1;
        foreach (int entryTime in npc.Schedule.Keys)
        {
            if (entryTime < time && entryTime > key)
                key = entryTime;
        }

        if (key < 0 || npc.Schedule[key] is not { } entry)
            return;

        GameLocation? location = Game1.getLocationFromName(entry.targetLocationName);
        if (location is null)
            return;

        npc.queuedSchedulePaths.Clear();
        npc.controller = null;
        npc.temporaryController = null;
        npc.Halt();
        Game1.warpCharacter(npc, location, new Vector2(entry.targetTile.X, entry.targetTile.Y));
        npc.faceDirection(entry.facingDirection);
        npc.previousEndPoint = entry.targetTile;
        npc.lastAttemptedSchedule = key;
        npc.StartActivityRouteEndBehavior(entry.endOfRouteBehavior, entry.endOfRouteMessage);
    }

    private bool TryStartPath(NPC npc)
    {
        if (npc.currentLocation is null || Game1.player is null || Game1.currentLocation is null)
            return false;
        if (npc.controller is not null)
            return true;

        Point target = FindStandingTile(Game1.currentLocation, Game1.player.TilePoint, npc);
        if (target.X < 0 || target.Y < 0)
            return false;
        if (npc.TilePoint == target)
            return true;

        try
        {
            var controller = new PathFindController(npc, npc.currentLocation, target, -1, clearMarriageDialogues: false);
            if (controller.pathToEndPoint is null || controller.pathToEndPoint.Count == 0)
                return false;
            npc.controller = controller;
            return true;
        }
        catch (Exception ex)
        {
            this.monitor.Log($"World Travel path failed for {npc.Name}: {ex.Message}", LogLevel.Trace);
            return false;
        }
    }

    private bool TryWarpNearPlayer(NPC npc)
    {
        if (Game1.player is null || Game1.currentLocation is null || Game1.eventUp || Game1.isWarping)
            return false;

        Point target = FindStandingTile(Game1.currentLocation, Game1.player.TilePoint, npc);
        if (target.X < 0 || target.Y < 0)
            return false;

        try
        {
            npc.controller = null;
            npc.temporaryController = null;
            npc.Halt();
            Game1.warpCharacter(npc, Game1.currentLocation, new Vector2(target.X, target.Y));
            npc.faceGeneralDirection(Game1.player.getStandingPosition(), 0, false, false);
            return true;
        }
        catch (Exception ex)
        {
            this.monitor.Log($"World Travel companion warp failed for {npc.Name}: {ex.Message}", LogLevel.Trace);
            return false;
        }
    }

    private static Point FindStandingTile(GameLocation location, Point origin, NPC npc)
    {
        var candidates = new List<Point>
        {
            new(origin.X, origin.Y + 1),
            new(origin.X - 1, origin.Y),
            new(origin.X + 1, origin.Y),
            new(origin.X, origin.Y - 1)
        };
        for (int radius = 1; radius <= 3; radius++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                        continue;
                    candidates.Add(new Point(origin.X + dx, origin.Y + dy));
                }
            }
        }

        foreach (Point candidate in candidates.Distinct())
        {
            if (candidate == origin || !CanStand(location, candidate, npc))
                continue;
            return candidate;
        }
        return new Point(-1, -1);
    }

    private static bool CanStand(GameLocation location, Point tile, NPC npc)
    {
        try
        {
            var vector = new Vector2(tile.X, tile.Y);
            if (!location.isTileOnMap(vector) || !location.isTilePassable(vector) || location.isWaterTile(tile.X, tile.Y))
                return false;
            return location.characters.All(character => ReferenceEquals(character, npc) || character.TilePoint != tile);
        }
        catch
        {
            return false;
        }
    }

    private NPC? FindNpc(string name)
    {
        NPC? direct = Game1.getCharacterFromName(name);
        if (direct is not null)
            return direct;
        foreach (GameLocation location in Game1.locations)
        {
            foreach (NPC npc in location.characters.OfType<NPC>())
            {
                if (string.Equals(npc.Name, name, StringComparison.OrdinalIgnoreCase))
                    return npc;
            }
        }
        return null;
    }
}