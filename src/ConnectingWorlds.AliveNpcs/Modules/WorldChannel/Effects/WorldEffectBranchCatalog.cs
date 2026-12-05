using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class WorldEffectBranchFile
{
    public int SchemaVersion { get; set; } = 1;
    public List<WorldEffectBranch> Branches { get; set; } = new();
}

internal sealed class WorldEffectBranchCatalog
{
    private const string EffectCatalogPath = WorldChannelAssetPaths.EffectCatalog;
    private const string BindingPath = WorldChannelAssetPaths.LocationEffectBindings;

    private WorldEffectBranchCatalog(IReadOnlyList<WorldEffectBranch> branches)
    {
        this.Branches = branches;
    }

    public IReadOnlyList<WorldEffectBranch> Branches { get; }

    public static WorldEffectBranchCatalog Load(
        IModHelper helper,
        IMonitor monitor,
        WorldChannelContentCatalog content)
    {
        try
        {
            WorldEffectCatalogFile catalog = helper.Data.ReadJsonFile<WorldEffectCatalogFile>(EffectCatalogPath)
                ?? throw new InvalidDataException($"Could not read {EffectCatalogPath}.");
            LocationEffectBindingFile bindings = helper.Data.ReadJsonFile<LocationEffectBindingFile>(BindingPath)
                ?? throw new InvalidDataException($"Could not read {BindingPath}.");
            List<WorldLocation> locations = WorldLocationCatalog.Load(helper, monitor, content).All.ToList();

            foreach (WorldEffectDefinition effect in catalog.Effects)
                content.Apply(effect);
            foreach (LocationEffectBinding binding in bindings.Bindings)
                content.Apply(binding);
            foreach (GlobalEffectBinding binding in bindings.GlobalBindings)
                content.Apply(binding);

            List<WorldEffectBranch> branches = WorldEffectBranchComposer.Compose(
                catalog.Effects,
                bindings.Bindings,
                bindings.GlobalBindings,
                locations).ToList();

            monitor.Log(
                $"World effects loaded: {catalog.Effects.Count} definitions, {bindings.Bindings.Count} location bindings, {bindings.GlobalBindings.Count} global bindings, {branches.Count} composed branches.",
                LogLevel.Trace);
            return new WorldEffectBranchCatalog(branches);
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not load World effect catalog/bindings: {ex.Message}. Continuing without code effects.", LogLevel.Error);
            return new WorldEffectBranchCatalog(Array.Empty<WorldEffectBranch>());
        }
    }
    public static WorldEffectBranchCatalog FromBranches(IEnumerable<WorldEffectBranch>? branches)
    {
        return new WorldEffectBranchCatalog(Normalize(branches));
    }

    private static List<WorldEffectBranch> Normalize(IEnumerable<WorldEffectBranch>? branches)
    {
        List<WorldEffectBranch> result = (branches ?? Enumerable.Empty<WorldEffectBranch>())
            .Where(branch => branch is not null)
            .Select(branch =>
            {
                branch.Normalize();
                return branch;
            })
            .Where(branch => !string.IsNullOrWhiteSpace(branch.Id) && !string.IsNullOrWhiteSpace(branch.HandlerId))
            .GroupBy(branch => branch.Id, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();

        return result;
    }
}
