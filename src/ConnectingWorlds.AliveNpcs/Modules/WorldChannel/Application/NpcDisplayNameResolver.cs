using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Resolves an NPC internal name to the current game display name without leaking localization tokens.</summary>
internal static class NpcDisplayNameResolver
{
    public static string Resolve(string? npcName)
    {
        string fallback = (npcName ?? "").Trim();
        if (fallback.Length == 0)
            return "";

        try
        {
            string display = (Game1.getCharacterFromName(fallback, mustBeVillager: false)?.displayName ?? "").Trim();
            if (IsUsable(display))
                return display;
        }
        catch
        {
        }

        try
        {
            if (NPC.TryGetData(fallback, out var data))
            {
                string display = (data.DisplayName ?? "").Trim();
                if (IsUsable(display))
                    return display;
            }
        }
        catch
        {
        }

        return fallback;
    }

    private static bool IsUsable(string display)
    {
        return display.Length > 0
            && !display.Contains("[LocalizedText", System.StringComparison.OrdinalIgnoreCase);
    }
}