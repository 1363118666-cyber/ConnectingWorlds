using System;
using ConnectingWorlds.AliveNpcs.Core.Config;
using GenericModConfigMenu;
using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs.Integrations.GenericModConfigMenu;

internal sealed class GenericModConfigMenuBackend : IConfigMenuBackend
{
    private readonly IGenericModConfigMenuApi api;
    private readonly IManifest manifest;

    public GenericModConfigMenuBackend(IGenericModConfigMenuApi api, IManifest manifest)
    {
        this.api = api ?? throw new ArgumentNullException(nameof(api));
        this.manifest = manifest ?? throw new ArgumentNullException(nameof(manifest));
    }

    public void Register(Action reset, Action save)
    {
        this.api.Register(this.manifest, reset, save);
    }

    public void AddBoolOption(
        string fieldId,
        Func<bool> getValue,
        Action<bool> setValue,
        Func<string> name,
        Func<string> tooltip)
    {
        this.api.AddBoolOption(
            this.manifest,
            getValue,
            setValue,
            name,
            tooltip,
            fieldId);
    }

    public void AddKeybindOption(
        string fieldId,
        string defaultValue,
        Func<string> getValue,
        Action<string> setValue,
        Func<string> name,
        Func<string> tooltip)
    {
        this.api.AddKeybind(
            this.manifest,
            () => ParseKey(getValue(), defaultValue),
            value => setValue(value.ToString()),
            name,
            tooltip,
            fieldId);
    }

    private static SButton ParseKey(string? value, string defaultValue)
    {
        if (Enum.TryParse(value, ignoreCase: true, out SButton configured))
            return configured;
        return Enum.TryParse(defaultValue, ignoreCase: true, out SButton fallback)
            ? fallback
            : SButton.None;
    }
}