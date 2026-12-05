using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class WorldFactText
{
    public static string BuildTitle(string? episodeTitle, string? locationName, WorldChannelText text)
    {
        return text.Get("world-tv.fact.title", new Dictionary<string, string>
        {
            ["program"] = text.ProgramName(episodeTitle),
            ["location"] = (locationName ?? "").Trim()
        });
    }
}
