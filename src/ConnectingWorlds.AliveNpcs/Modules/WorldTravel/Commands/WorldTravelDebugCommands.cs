using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

internal static class WorldTravelDebugCommands
{
    public static void Register(IModHelper helper, IMonitor monitor, WorldTravelModule module)
    {
        helper.ConsoleCommands.Add("cw_travel_status", "Show World Travel state.", (_, _) =>
            monitor.Log(module.DebugStatus(), LogLevel.Info));

        helper.ConsoleCommands.Add("cw_travel_record", "Record the current tile as a destination.", (_, _) =>
        {
            if (module.TryRecordCurrentAnchor(out TravelDestination? destination, out string error))
                monitor.Log($"Recorded destination: {destination!.DisplayName} ({destination.LocationUniqueName} {destination.TileX},{destination.TileY}).", LogLevel.Info);
            else
                monitor.Log(error, LogLevel.Warn);
        });

        helper.ConsoleCommands.Add("cw_travel_activate", "Move the next scheduled ticket to the current time and activate waiting.", (_, _) =>
        {
            if (module.DebugActivateNextTicket())
                monitor.Log("Activation attempted. Run cw_travel_status.", LogLevel.Info);
            else
                monitor.Log("No scheduled ticket was available.", LogLevel.Warn);
        });

        helper.ConsoleCommands.Add("cw_travel_depart", "Depart the current waiting ticket immediately.", (_, _) =>
        {
            bool departed = module.TryDepartWaitingTicket();
            monitor.Log(departed ? "Departure succeeded." : "Departure failed; check the HUD/log.", departed ? LogLevel.Info : LogLevel.Warn);
        });

        helper.ConsoleCommands.Add("cw_travel_return", "Return home from the active trip.", (_, _) =>
        {
            bool returned = module.TryReturnHome();
            monitor.Log(returned ? "Return succeeded." : "Return failed; check the HUD/log.", returned ? LogLevel.Info : LogLevel.Warn);
        });
    }
}