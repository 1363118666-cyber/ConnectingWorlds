namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class NewsPromptPolicy
{
    public static string GetLengthInstruction(int importance, NewsLayout layout)
    {
        return layout == NewsLayout.Brief
            ? "Write 1 to 2 short sentences."
            : GetLengthInstruction(importance);
    }

    public static string GetLengthInstruction(int importance)
    {
        return importance switch
        {
            <= 2 => "Write 3 to 5 short sentences.",
            3 => "Write 4 to 6 short sentences.",
            _ => "Write 5 to 7 short sentences."
        };
    }
}