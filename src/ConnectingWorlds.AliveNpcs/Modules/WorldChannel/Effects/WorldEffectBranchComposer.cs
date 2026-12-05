using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class WorldEffectBranchComposer
{
    public static IReadOnlyList<WorldEffectBranch> Compose(
        IReadOnlyList<WorldEffectDefinition> definitions,
        IReadOnlyList<LocationEffectBinding> bindings,
        IReadOnlyList<GlobalEffectBinding> globalBindings,
        IReadOnlyList<WorldLocation> locations)
    {
        Dictionary<string, WorldEffectDefinition> effects = NormalizeDefinitions(definitions);
        Dictionary<string, WorldLocation> locationById = locations
            .Select(location =>
            {
                location.Normalize();
                return location;
            })
            .Where(location => !string.IsNullOrWhiteSpace(location.Id))
            .GroupBy(location => location.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        HashSet<string> bindingIds = new(StringComparer.OrdinalIgnoreCase);
        List<WorldEffectBranch> result = new();
        HashSet<string> identities = new(StringComparer.OrdinalIgnoreCase);

        foreach (LocationEffectBinding binding in bindings)
        {
            binding.Normalize();
            if (!binding.Enabled)
                continue;
            ValidateBindingId(binding.Id, bindingIds);
            ValidateWeight(binding.Weight);
            if (!effects.TryGetValue(binding.EffectId, out WorldEffectDefinition? effect))
                throw new InvalidDataException($"Binding '{binding.Id}' references missing effect '{binding.EffectId}'.");
            if (effect.IsFallback)
                throw new InvalidDataException($"Location binding '{binding.Id}' cannot reference fallback effect '{binding.EffectId}'.");
            if (!locationById.TryGetValue(binding.LocationId, out WorldLocation? location))
                throw new InvalidDataException($"Binding '{binding.Id}' references missing location '{binding.LocationId}'.");
            ValidateAngles(binding, location);
            string identity = $"{binding.LocationId}|{binding.EffectId}|{string.Join(",", binding.AngleIds.OrderBy(id => id, StringComparer.OrdinalIgnoreCase))}";
            if (!identities.Add(identity))
                throw new InvalidDataException($"Duplicate binding identity '{identity}'.");
            result.Add(CreateLocationBranch(binding, effect));
        }

        foreach (GlobalEffectBinding binding in globalBindings)
        {
            binding.Normalize();
            if (!binding.Enabled)
                continue;
            ValidateBindingId(binding.Id, bindingIds);
            ValidateWeight(binding.Weight);
            if (!effects.TryGetValue(binding.EffectId, out WorldEffectDefinition? effect))
                throw new InvalidDataException($"Global binding '{binding.Id}' references missing effect '{binding.EffectId}'.");
            if (!effect.IsFallback)
                throw new InvalidDataException($"Global binding '{binding.Id}' must reference a fallback effect.");
            result.Add(CreateGlobalBranch(binding, effect));
        }

        foreach (WorldEffectBranch branch in result)
            branch.Normalize();

        return result;
    }

    private static Dictionary<string, WorldEffectDefinition> NormalizeDefinitions(IReadOnlyList<WorldEffectDefinition> definitions)
    {
        Dictionary<string, WorldEffectDefinition> result = new(StringComparer.OrdinalIgnoreCase);
        foreach (WorldEffectDefinition effect in definitions)
        {
            effect.Normalize();
            ValidateEffect(effect);
            if (!result.TryAdd(effect.Id, effect))
                throw new InvalidDataException($"Duplicate effect id '{effect.Id}'.");
        }

        return result;
    }

    private static void ValidateEffect(WorldEffectDefinition effect)
    {
        if (string.IsNullOrWhiteSpace(effect.Id))
            throw new InvalidDataException("Effect id is required.");
        if (string.IsNullOrWhiteSpace(effect.HandlerId) || string.IsNullOrWhiteSpace(effect.Kind))
            throw new InvalidDataException($"Effect '{effect.Id}' requires HandlerId and Kind.");
        if (effect.ImportanceMin < 1 || effect.ImportanceMax > 5 || effect.ImportanceMin > effect.ImportanceMax)
            throw new InvalidDataException($"Effect '{effect.Id}' has invalid importance range.");

        bool validPriceShape = effect.HandlerId == "price"
            && (effect.Kind == EconomicEffectKinds.SellBonus || effect.Kind == EconomicEffectKinds.ShopDiscount)
            && !string.IsNullOrWhiteSpace(effect.CategoryGroupId);
        bool validLotteryShape = effect.HandlerId == "lottery"
            && effect.Kind == LotteryEffectKinds.LuckyAudience
            && string.IsNullOrWhiteSpace(effect.CategoryGroupId);
        if (!validPriceShape && !validLotteryShape)
            throw new InvalidDataException($"Effect '{effect.Id}' has an unsupported handler/kind/category combination.");
    }

    private static void ValidateBindingId(string id, HashSet<string> ids)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new InvalidDataException("Binding id is required.");
        if (!ids.Add(id))
            throw new InvalidDataException($"Duplicate binding id '{id}'.");
    }

    private static void ValidateWeight(int weight)
    {
        if (weight <= 0)
            throw new InvalidDataException("Binding weight must be positive.");
    }

    private static void ValidateAngles(LocationEffectBinding binding, WorldLocation location)
    {
        HashSet<string> available = location.NewsAngles
            .Select(angle => angle.Id)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        string? missing = binding.AngleIds.FirstOrDefault(angle => !available.Contains(angle));
        if (missing is not null)
            throw new InvalidDataException($"Binding '{binding.Id}' references unknown angle '{missing}' for location '{location.Id}'.");
    }

    private static WorldEffectBranch CreateLocationBranch(LocationEffectBinding binding, WorldEffectDefinition effect)
    {
        return new WorldEffectBranch
        {
            Id = binding.Id,
            HandlerId = effect.HandlerId,
            Kind = effect.Kind,
            CategoryGroupId = effect.CategoryGroupId,
            ImportanceMin = effect.ImportanceMin,
            ImportanceMax = effect.ImportanceMax,
            IsFallback = effect.IsFallback,
            LocationIds = new List<string> { binding.LocationId },
            AngleIds = new List<string>(binding.AngleIds),
            CauseHint = binding.CauseHint,
            MemoryFact = effect.MemoryFact,
            CauseTags = new List<string>(binding.CauseTags),
            FollowUpTags = new List<string>(binding.FollowUpTags),
            InterestTags = new List<string>(binding.InterestTags),
            Weight = binding.Weight,
            SupportsFollowUp = binding.SupportsFollowUp
        };
    }

    private static WorldEffectBranch CreateGlobalBranch(GlobalEffectBinding binding, WorldEffectDefinition effect)
    {
        return new WorldEffectBranch
        {
            Id = binding.Id,
            HandlerId = effect.HandlerId,
            Kind = effect.Kind,
            CategoryGroupId = effect.CategoryGroupId,
            ImportanceMin = effect.ImportanceMin,
            ImportanceMax = effect.ImportanceMax,
            IsFallback = effect.IsFallback,
            CauseHint = binding.CauseHint,
            MemoryFact = effect.MemoryFact,
            CauseTags = new List<string>(binding.CauseTags),
            FollowUpTags = new List<string>(binding.FollowUpTags),
            InterestTags = new List<string>(binding.InterestTags),
            Weight = binding.Weight,
            SupportsFollowUp = binding.SupportsFollowUp
        };
    }
}

