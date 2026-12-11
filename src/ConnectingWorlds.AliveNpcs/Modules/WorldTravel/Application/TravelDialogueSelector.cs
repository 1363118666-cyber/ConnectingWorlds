using System;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public static class TravelDialogueSelector
{
    public static string Select(
        TravelDialogueStateSnapshot? state,
        TravelDialogueContext? context)
    {
        if (state?.Orders is not { Count: > 0 } || context is null)
            return "";

        string npcName = (context.NpcName ?? "").Trim();
        if (npcName.Length == 0)
            return "";

        TravelDialogueOrderSnapshot? active = state.Orders.FirstOrDefault(order =>
            order.Status == TravelOrderStatus.Active
            && order.CompanionNpcNames.Any(name =>
                string.Equals(name, npcName, StringComparison.OrdinalIgnoreCase)));
        return active is null ? "" : (active.ActivePromptBlock ?? "").Trim();
    }
}