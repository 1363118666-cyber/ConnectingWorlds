namespace ConnectingWorlds.AliveNpcs.Core.Config;

/// <summary>Player-level settings shared by all modules.</summary>
public sealed class ModConfig
{
    public const string DefaultRecordTravelDestinationKey = "D4";
    public const string DefaultReturnTravelDestinationKey = "D5";
    public const string DefaultSelectPlaceAreaKey = "D6";

    /// <summary>Whether debug commands are registered with SMAPI.</summary>
    public bool EnableDebugCommands { get; set; } = true;

    /// <summary>SMAPI key name used to record the tile under the player as a World Travel destination.</summary>
    public string RecordTravelDestinationKey { get; set; } = DefaultRecordTravelDestinationKey;

    /// <summary>SMAPI key name used to return home from an active World Travel trip.</summary>
    public string ReturnTravelDestinationKey { get; set; } = DefaultReturnTravelDestinationKey;

    /// <summary>SMAPI key name used to start selecting a place area on the current map.</summary>
    public string SelectPlaceAreaKey { get; set; } = DefaultSelectPlaceAreaKey;

    public void ResetToDefaults()
    {
        this.EnableDebugCommands = true;
        this.RecordTravelDestinationKey = DefaultRecordTravelDestinationKey;
        this.ReturnTravelDestinationKey = DefaultReturnTravelDestinationKey;
        this.SelectPlaceAreaKey = DefaultSelectPlaceAreaKey;
    }

    public void Normalize()
    {
        this.RecordTravelDestinationKey = NormalizeKey(
            this.RecordTravelDestinationKey,
            DefaultRecordTravelDestinationKey);
        this.ReturnTravelDestinationKey = NormalizeKey(
            this.ReturnTravelDestinationKey,
            DefaultReturnTravelDestinationKey);
        this.SelectPlaceAreaKey = NormalizeKey(
            this.SelectPlaceAreaKey,
            DefaultSelectPlaceAreaKey);
    }

    private static string NormalizeKey(string? value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }
}