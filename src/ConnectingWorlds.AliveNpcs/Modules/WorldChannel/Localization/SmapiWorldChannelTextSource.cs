using System;
using System.Collections.Generic;
using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class SmapiWorldChannelTextSource : IWorldChannelTextSource
{
    private readonly ITranslationHelper Translation;

    public SmapiWorldChannelTextSource(ITranslationHelper translation)
    {
        this.Translation = translation;
    }

    public string? Get(string key, IReadOnlyDictionary<string, string>? tokens)
    {
        try
        {
            string? value = tokens is null
                ? this.Translation.Get(key)?.ToString()
                : this.Translation.Get(key, new Dictionary<string, string>(tokens))?.ToString();
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }
        catch
        {
            return null;
        }
    }
}

internal static class WorldChannelTextFactory
{
    public static WorldChannelText Create(ITranslationHelper translation)
    {
        return new WorldChannelText(new SmapiWorldChannelTextSource(translation));
    }
}
