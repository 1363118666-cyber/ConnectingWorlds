namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class TvGenerationGate
{
    public static bool ShouldStart(
        bool worldReady,
        bool programEnabled,
        bool airsToday,
        bool hasTodayEpisode,
        bool isGenerating)
    {
        return worldReady
            && programEnabled
            && airsToday
            && !hasTodayEpisode
            && !isGenerating;
    }
}