using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>
/// Resolves long display text from a language layer, falling back to the default layer.
/// Stable IDs, tags, weights, importance, and bindings are never changed here.
/// </summary>
internal sealed class WorldChannelContentCatalog
{
    private readonly WorldChannelContentFile Fallback;
    private readonly WorldChannelContentFile Localized;

    private WorldChannelContentCatalog(
        WorldChannelContentFile fallback,
        WorldChannelContentFile? localized)
    {
        this.Fallback = Normalize(fallback);
        this.Localized = Normalize(localized ?? new WorldChannelContentFile());
    }

    public static WorldChannelContentCatalog Create(
        WorldChannelContentFile fallback,
        WorldChannelContentFile? localized)
    {
        return new WorldChannelContentCatalog(
            fallback ?? throw new ArgumentNullException(nameof(fallback)),
            localized);
    }

    public void Apply(WorldLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        WorldLocationContent? localized = Find(this.Localized.Locations, location.Id);
        WorldLocationContent? fallback = Find(this.Fallback.Locations, location.Id);

        location.Name = FirstText(localized?.Name, fallback?.Name, location.Name);
        location.Summary = FirstText(localized?.Summary, fallback?.Summary, location.Summary);
        location.Tone = FirstText(localized?.Tone, fallback?.Tone, location.Tone);
        location.Background = FirstText(localized?.Background, fallback?.Background, location.Background);

        foreach (WorldLandmark landmark in location.Landmarks ?? Enumerable.Empty<WorldLandmark>())
        {
            WorldLandmarkContent? localizedLandmark = Find(localized?.Landmarks, landmark.Id);
            WorldLandmarkContent? fallbackLandmark = Find(fallback?.Landmarks, landmark.Id);
            landmark.Name = FirstText(localizedLandmark?.Name, fallbackLandmark?.Name, landmark.Name);
            landmark.Description = FirstText(
                localizedLandmark?.Description,
                fallbackLandmark?.Description,
                landmark.Description);
        }

        foreach (WorldGroup group in location.Groups ?? Enumerable.Empty<WorldGroup>())
        {
            WorldGroupContent? localizedGroup = Find(localized?.Groups, group.Id);
            WorldGroupContent? fallbackGroup = Find(fallback?.Groups, group.Id);
            group.Name = FirstText(localizedGroup?.Name, fallbackGroup?.Name, group.Name);
            group.Interests = FirstList(
                localizedGroup?.Interests,
                fallbackGroup?.Interests,
                group.Interests);
        }

        foreach (WorldNewsAngle angle in location.NewsAngles ?? Enumerable.Empty<WorldNewsAngle>())
        {
            WorldNewsAngleContent? localizedAngle = Find(localized?.NewsAngles, angle.Id);
            WorldNewsAngleContent? fallbackAngle = Find(fallback?.NewsAngles, angle.Id);
            angle.Description = FirstText(
                localizedAngle?.Description,
                fallbackAngle?.Description,
                angle.Description);
            angle.Examples = FirstList(
                localizedAngle?.Examples,
                fallbackAngle?.Examples,
                angle.Examples);
        }

        location.Constraints = FirstList(
            localized?.Constraints,
            fallback?.Constraints,
            location.Constraints);
    }

    public void Apply(WorldEffectDefinition effect)
    {
        ArgumentNullException.ThrowIfNull(effect);
        WorldEffectContent? localized = Find(this.Localized.Effects, effect.Id);
        WorldEffectContent? fallback = Find(this.Fallback.Effects, effect.Id);

        effect.DisplayName = FirstText(localized?.DisplayName, fallback?.DisplayName, effect.DisplayName);
        effect.MemoryFact = FirstText(localized?.MemoryFact, fallback?.MemoryFact, effect.MemoryFact);
        effect.Description = FirstText(localized?.Description, fallback?.Description, effect.Description);
        effect.TriggerScenarios = FirstList(
            localized?.TriggerScenarios,
            fallback?.TriggerScenarios,
            effect.TriggerScenarios);
    }

    public void Apply(LocationEffectBinding binding)
    {
        ArgumentNullException.ThrowIfNull(binding);
        WorldBindingContent? localized = Find(this.Localized.Bindings, binding.Id);
        WorldBindingContent? fallback = Find(this.Fallback.Bindings, binding.Id);
        binding.CauseHint = FirstText(localized?.CauseHint, fallback?.CauseHint, binding.CauseHint);
    }

    public void Apply(GlobalEffectBinding binding)
    {
        ArgumentNullException.ThrowIfNull(binding);
        WorldBindingContent? localized = Find(this.Localized.GlobalBindings, binding.Id);
        WorldBindingContent? fallback = Find(this.Fallback.GlobalBindings, binding.Id);
        binding.CauseHint = FirstText(localized?.CauseHint, fallback?.CauseHint, binding.CauseHint);
    }

    public void Apply(EconomyEffectConfig economy)
    {
        ArgumentNullException.ThrowIfNull(economy);
        economy.CategoryLabels ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        ApplyLabels(this.Fallback.CategoryLabels);
        ApplyLabels(this.Localized.CategoryLabels);

        void ApplyLabels(IReadOnlyDictionary<string, string> labels)
        {
            foreach ((string id, string text) in labels)
            {
                if (!string.IsNullOrWhiteSpace(text))
                    economy.CategoryLabels[id] = text;
            }
        }
    }

    public string? GetTargetedNewsTemplate(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return null;
        return FirstTextOrNull(
            Find(this.Localized.TargetedNews?.Templates, key),
            Find(this.Fallback.TargetedNews?.Templates, key));
    }

    public string GetTargetedNewsInterestLabel(string id)
    {
        string normalized = (id ?? "").Trim();
        if (normalized.Length == 0)
            return "";
        return FirstText(
            Find(this.Localized.TargetedNews?.InterestLabels, normalized),
            Find(this.Fallback.TargetedNews?.InterestLabels, normalized),
            normalized);
    }

    private static TargetedNewsContent CopyTargetedNews(TargetedNewsContent? content)
    {
        return new TargetedNewsContent
        {
            Templates = Copy(content?.Templates, value => value ?? ""),
            InterestLabels = Copy(content?.InterestLabels, value => value ?? "")
        };
    }

    private static string? FirstTextOrNull(params string?[] values)
    {
        return values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();
    }
    private static WorldChannelContentFile Normalize(WorldChannelContentFile content)
    {
        return new WorldChannelContentFile
        {
            SchemaVersion = content.SchemaVersion,
            Locations = Copy(content.Locations, value => new WorldLocationContent
            {
                Name = value.Name ?? "",
                Summary = value.Summary ?? "",
                Tone = value.Tone ?? "",
                Background = value.Background ?? "",
                Landmarks = Copy(value.Landmarks, item => new WorldLandmarkContent
                {
                    Name = item.Name ?? "",
                    Description = item.Description ?? ""
                }),
                Groups = Copy(value.Groups, item => new WorldGroupContent
                {
                    Name = item.Name ?? "",
                    Interests = CleanList(item.Interests)
                }),
                NewsAngles = Copy(value.NewsAngles, item => new WorldNewsAngleContent
                {
                    Description = item.Description ?? "",
                    Examples = CleanList(item.Examples)
                }),
                Constraints = CleanList(value.Constraints)
            }),
            Effects = Copy(content.Effects, value => new WorldEffectContent
            {
                DisplayName = value.DisplayName ?? "",
                MemoryFact = value.MemoryFact ?? "",
                Description = value.Description ?? "",
                TriggerScenarios = CleanList(value.TriggerScenarios)
            }),
            Bindings = Copy(content.Bindings, value => new WorldBindingContent
            {
                CauseHint = value.CauseHint ?? ""
            }),
            GlobalBindings = Copy(content.GlobalBindings, value => new WorldBindingContent
            {
                CauseHint = value.CauseHint ?? ""
            }),
            TargetedNews = CopyTargetedNews(content.TargetedNews),
            CategoryLabels = (content.CategoryLabels ?? new Dictionary<string, string>())
                .Where(pair => !string.IsNullOrWhiteSpace(pair.Key))
                .ToDictionary(pair => pair.Key, pair => pair.Value ?? "", StringComparer.OrdinalIgnoreCase)
        };
    }

    private static Dictionary<string, T> Copy<T>(
        IReadOnlyDictionary<string, T>? source,
        Func<T, T> map)
    {
        var result = new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase);
        if (source is null)
            return result;

        foreach ((string key, T value) in source)
        {
            if (!string.IsNullOrWhiteSpace(key) && value is not null)
                result[key] = map(value);
        }

        return result;
    }

    private static List<string> CleanList(IEnumerable<string>? values)
    {
        return (values ?? Enumerable.Empty<string>())
            .Select(value => (value ?? "").Trim())
            .Where(value => value.Length > 0)
            .ToList();
    }

    private static T? Find<T>(IReadOnlyDictionary<string, T>? values, string id)
        where T : class
    {
        if (values is null || string.IsNullOrWhiteSpace(id))
            return null;

        return values.TryGetValue(id, out T? value) ? value : null;
    }

    private static string FirstText(params string?[] values)
    {
        return values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim() ?? "";
    }

    private static List<string> FirstList(
        IEnumerable<string>? preferred,
        IEnumerable<string>? fallback,
        IEnumerable<string>? existing)
    {
        List<string> preferredValues = CleanList(preferred);
        if (preferredValues.Count > 0)
            return preferredValues;

        List<string> fallbackValues = CleanList(fallback);
        if (fallbackValues.Count > 0)
            return fallbackValues;

        return CleanList(existing);
    }
}
