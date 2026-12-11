using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public enum TravelDestinationRenameStatus
{
    Success = 0,
    DestinationMissing = 1,
    EmptyName = 2,
    NameTooLong = 3,
    SaveFailed = 4
}

public sealed class TravelDestinationRenameResult
{
    public TravelDestinationRenameStatus Status { get; init; }
}

public static class TravelDestinationRenameService
{
    public const int MaxDisplayNameLength = 60;

    public static TravelDestinationRenameResult TryRename(
        TravelDestination? destination,
        string? displayName,
        Func<bool>? persist)
    {
        if (destination is null)
            return new TravelDestinationRenameResult { Status = TravelDestinationRenameStatus.DestinationMissing };

        string normalized = (displayName ?? "").Trim();
        if (normalized.Length == 0)
            return new TravelDestinationRenameResult { Status = TravelDestinationRenameStatus.EmptyName };
        if (normalized.Length > MaxDisplayNameLength)
            return new TravelDestinationRenameResult { Status = TravelDestinationRenameStatus.NameTooLong };

        string previousName = destination.DisplayName;
        DateTime previousUpdated = destination.UpdatedUtc;
        destination.DisplayName = normalized;
        destination.UpdatedUtc = DateTime.UtcNow;

        bool saved = false;
        try
        {
            saved = persist?.Invoke() == true;
        }
        catch
        {
            saved = false;
        }

        if (!saved)
        {
            destination.DisplayName = previousName;
            destination.UpdatedUtc = previousUpdated;
            return new TravelDestinationRenameResult { Status = TravelDestinationRenameStatus.SaveFailed };
        }

        return new TravelDestinationRenameResult { Status = TravelDestinationRenameStatus.Success };
    }
}