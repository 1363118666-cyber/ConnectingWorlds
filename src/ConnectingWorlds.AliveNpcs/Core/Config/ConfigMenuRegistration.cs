using System;

namespace ConnectingWorlds.AliveNpcs.Core.Config;

/// <summary>Declares the shared config page once, independent of the menu implementation.</summary>
internal static class ConfigMenuRegistration
{
    internal const string EnableDebugCommandsFieldId = "enable-debug-commands";
    internal const string RecordTravelDestinationKeyFieldId = "record-travel-destination-key";
    internal const string ReturnTravelDestinationKeyFieldId = "return-travel-destination-key";
    internal const string SelectPlaceAreaKeyFieldId = "select-place-area-key";

    public static void Register(
        IConfigMenuBackend backend,
        ModConfig config,
        Func<string, string> translate,
        Action persist,
        Action apply)
    {
        if (backend is null)
            throw new ArgumentNullException(nameof(backend));
        if (config is null)
            throw new ArgumentNullException(nameof(config));
        if (translate is null)
            throw new ArgumentNullException(nameof(translate));
        if (persist is null)
            throw new ArgumentNullException(nameof(persist));
        if (apply is null)
            throw new ArgumentNullException(nameof(apply));

        void Save()
        {
            config.Normalize();
            persist();
            apply();
        }

        void Reset()
        {
            config.ResetToDefaults();
            persist();
            apply();
        }

        backend.Register(Reset, Save);
        backend.AddBoolOption(
            EnableDebugCommandsFieldId,
            () => config.EnableDebugCommands,
            value => config.EnableDebugCommands = value,
            () => translate("config.enable-debug-commands.name"),
            () => translate("config.enable-debug-commands.tooltip"));
        backend.AddKeybindOption(
            RecordTravelDestinationKeyFieldId,
            ModConfig.DefaultRecordTravelDestinationKey,
            () => config.RecordTravelDestinationKey,
            value => config.RecordTravelDestinationKey = value,
            () => translate("config.record-travel-key.name"),
            () => translate("config.record-travel-key.tooltip"));
        backend.AddKeybindOption(
            ReturnTravelDestinationKeyFieldId,
            ModConfig.DefaultReturnTravelDestinationKey,
            () => config.ReturnTravelDestinationKey,
            value => config.ReturnTravelDestinationKey = value,
            () => translate("config.return-travel-key.name"),
            () => translate("config.return-travel-key.tooltip"));
        backend.AddKeybindOption(
            SelectPlaceAreaKeyFieldId,
            ModConfig.DefaultSelectPlaceAreaKey,
            () => config.SelectPlaceAreaKey,
            value => config.SelectPlaceAreaKey = value,
            () => translate("config.select-place-area-key.name"),
            () => translate("config.select-place-area-key.tooltip"));
    }
}