using System;
using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public static class TravelDepartureOptions
{
    public const int DaysAvailable = 7;
    public const int DefaultTime = 1000;

    private static readonly int[] Slots = { 600, 700, 800, 900, 1000, 1100, 1200 };

    public static IReadOnlyList<int> TimeSlots => Slots;

    public static int FirstDay(int today) => Math.Max(0, today) + 1;

    public static int LastDay(int today) => FirstDay(today) + DaysAvailable - 1;

    public static int DefaultDay(int today) => FirstDay(today);

    public static int StepDay(int selectedDay, int offset, int today)
    {
        int direction = Math.Sign(offset);
        return Math.Clamp(selectedDay + direction, FirstDay(today), LastDay(today));
    }

    public static int StepTime(int selectedTime, int offset)
    {
        int index = Array.IndexOf(Slots, selectedTime);
        if (index < 0)
            index = Array.IndexOf(Slots, DefaultTime);
        int target = Math.Clamp(index + Math.Sign(offset), 0, Slots.Length - 1);
        return Slots[target];
    }

    public static bool IsAllowed(int departureDay, int departureTime, int today)
    {
        return departureDay >= FirstDay(today)
            && departureDay <= LastDay(today)
            && Array.IndexOf(Slots, departureTime) >= 0;
    }
}

public sealed class TravelDepartureSelection
{
    private readonly int today;

    public TravelDepartureSelection(int today)
    {
        this.today = Math.Max(0, today);
        this.DepartureDay = TravelDepartureOptions.DefaultDay(this.today);
        this.DepartureTime = TravelDepartureOptions.DefaultTime;
    }

    public int DepartureDay { get; private set; }
    public int DepartureTime { get; private set; }

    public void PreviousDay() =>
        this.DepartureDay = TravelDepartureOptions.StepDay(this.DepartureDay, -1, this.today);

    public void NextDay() =>
        this.DepartureDay = TravelDepartureOptions.StepDay(this.DepartureDay, 1, this.today);

    public void PreviousTime() =>
        this.DepartureTime = TravelDepartureOptions.StepTime(this.DepartureTime, -1);

    public void NextTime() =>
        this.DepartureTime = TravelDepartureOptions.StepTime(this.DepartureTime, 1);

    public bool IsValidForCurrentDay(int currentDay) =>
        TravelDepartureOptions.IsAllowed(this.DepartureDay, this.DepartureTime, currentDay);
}