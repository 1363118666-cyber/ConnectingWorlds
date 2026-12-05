namespace ConnectingWorlds.AliveNpcs.Core.Config;

/// <summary>Player-level settings shared by all modules.</summary>
public sealed class ModConfig
{
    /// <summary>Whether debug commands are registered with SMAPI.</summary>
    public bool EnableDebugCommands { get; set; } = true;
}