using System;
using System.Text;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal readonly record struct TvDailyPlan(bool AirsToday);

internal static class TvScheduleMath
{
    public const int DailyAirChancePercent = 25;

    public static TvDailyPlan CreatePlan(ulong saveId, int totalDay, TvProgram program)
    {
        return CreatePlan(
            saveId,
            totalDay,
            program.Id,
            program.DailyAirChancePercent);
    }

    public static TvDailyPlan CreatePlan(
        ulong saveId,
        int totalDay,
        string programId,
        int dailyChancePercent = DailyAirChancePercent)
    {
        Random random = new(StableSeed($"{saveId}|{totalDay}|{programId}|daily-air"));
        int chance = Math.Clamp(dailyChancePercent, 0, 100);
        return new TvDailyPlan(random.Next(100) < chance);
    }

    internal static int StableSeed(string text)
    {
        ulong hash = 14695981039346656037UL;
        foreach (byte value in Encoding.UTF8.GetBytes(text))
        {
            hash ^= value;
            hash *= 1099511628211UL;
        }

        return (int)(hash ^ (hash >> 32));
    }
}