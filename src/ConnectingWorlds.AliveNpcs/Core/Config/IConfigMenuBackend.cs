using System;

namespace ConnectingWorlds.AliveNpcs.Core.Config;

/// <summary>Small UI boundary that keeps config registration independent of a specific menu mod.</summary>
internal interface IConfigMenuBackend
{
    void Register(Action reset, Action save);

    void AddBoolOption(
        string fieldId,
        Func<bool> getValue,
        Action<bool> setValue,
        Func<string> name,
        Func<string> tooltip);

    void AddKeybindOption(
        string fieldId,
        string defaultValue,
        Func<string> getValue,
        Action<string> setValue,
        Func<string> name,
        Func<string> tooltip);
}