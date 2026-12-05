using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldMap;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldMap;

public sealed class WorldMapKnowledgeServiceTests
{
    [Fact]
    public void Status_DistinguishesUnavailableUnlinkedLinkedAndMissing()
    {
        WorldMapPlace place = Place("place-a", "Emerald Forest", "");
        var bridge = new FakeBridge();
        var service = new WorldMapKnowledgeService(bridge);
        Assert.Equal(WorldMapKnowledgeStatus.Unavailable, service.GetStatus(place));

        bridge.IsAvailable = true;
        Assert.Equal(WorldMapKnowledgeStatus.NotLinked, service.GetStatus(place));

        place.KnowledgeId = "world-map.location.place-a";
        Assert.Equal(WorldMapKnowledgeStatus.Missing, service.GetStatus(place));

        bridge.Entries[place.KnowledgeId] = Entry(place.KnowledgeId, "Forest");
        Assert.Equal(WorldMapKnowledgeStatus.Linked, service.GetStatus(place));
    }

    [Fact]
    public void Snapshot_ReturnsStatusAndTitleWithOneEntryLookup()
    {
        WorldMapPlace place = Place("place-a", "Emerald Forest", "world-map.location.place-a");
        var bridge = new FakeBridge { IsAvailable = true };
        bridge.Entries[place.KnowledgeId] = Entry(place.KnowledgeId, "Forest title");
        var service = new WorldMapKnowledgeService(bridge);

        WorldMapKnowledgeSnapshot snapshot = service.GetSnapshot(place);

        Assert.Equal(WorldMapKnowledgeStatus.Linked, snapshot.Status);
        Assert.Equal("Forest title", snapshot.Title);
        Assert.Equal(1, bridge.GetEntryCalls);
    }

    [Fact]
    public void Snapshot_ReportsWhenAnUnlinkedSuggestedEntryStillExists()
    {
        WorldMapPlace place = Place("place-a", "Emerald Forest", "");
        var bridge = new FakeBridge { IsAvailable = true };
        string suggestedId = WorldMapKnowledgeService.SuggestedKnowledgeId(place);
        bridge.Entries[suggestedId] = Entry(suggestedId, "Original title");
        var service = new WorldMapKnowledgeService(bridge);

        WorldMapKnowledgeSnapshot snapshot = service.GetSnapshot(place);

        Assert.Equal(WorldMapKnowledgeStatus.NotLinked, snapshot.Status);
        Assert.True(snapshot.SuggestedEntryExists);
        Assert.Equal("Original title", snapshot.Title);
    }
    [Fact]
    public void SuggestedEntry_CanBeRecoveredAfterUnlinkWithoutLosingOriginalContent()
    {
        WorldMapPlace place = Place("place-a", "Emerald Forest", "");
        var bridge = new FakeBridge { IsAvailable = true };
        string suggestedId = WorldMapKnowledgeService.SuggestedKnowledgeId(place);
        bridge.Entries[suggestedId] = Entry(suggestedId, "Original forest knowledge");
        var service = new WorldMapKnowledgeService(bridge);

        WorldKnowledgeBridgeEntry? recovered = service.GetSuggestedEntry(place);

        Assert.NotNull(recovered);
        Assert.Equal("Original forest knowledge", recovered!.Title);
        Assert.Equal(suggestedId, recovered.Id);
    }
    [Fact]
    public void Unlink_ClearsKnowledgeIdOnlyAfterMapSaveSucceeds()
    {
        WorldMapPlace place = Place("place-a", "Emerald Forest", "world-map.location.place-a");
        var service = new WorldMapKnowledgeService(new FakeBridge { IsAvailable = true });

        Assert.True(service.Unlink(place, () => true));
        Assert.Equal("", place.KnowledgeId);

        place.KnowledgeId = "world-map.location.place-a";
        Assert.False(service.Unlink(place, () => false));
        Assert.Equal("world-map.location.place-a", place.KnowledgeId);
    }
    [Fact]
    public void BuildNewEntry_UsesStableIdAndPlaceDefaults()
    {
        WorldMapPlace place = Place("place-a", "Emerald Forest", "");
        var service = new WorldMapKnowledgeService(new FakeBridge { IsAvailable = true });

        WorldKnowledgeBridgeEntry entry = service.BuildNewEntry(place, "pt-BR");

        Assert.Equal("world-map.location.place-a", entry.Id);
        Assert.Equal("Emerald Forest", entry.Title);
        Assert.Equal(new[] { "Emerald Forest" }, entry.Keywords);
        Assert.Equal(WorldKnowledgeBridgeMatchMode.Any, entry.MatchMode);
        Assert.True(entry.Enabled);
        Assert.Equal("pt-BR", entry.SourceLocale);
        Assert.Equal("", place.KnowledgeId);
    }

    [Fact]
    public void Save_WritesKnowledgeIdOnlyAfterBridgeSuccess()
    {
        WorldMapPlace place = Place("place-a", "Emerald Forest", "");
        var bridge = new FakeBridge { IsAvailable = true };
        var service = new WorldMapKnowledgeService(bridge);

        WorldMapKnowledgeSaveOutcome result = service.Save(place, service.BuildNewEntry(place, "en"));

        Assert.Equal(WorldKnowledgeBridgeSaveStatus.Saved, result.Status);
        Assert.Equal("world-map.location.place-a", place.KnowledgeId);
        Assert.Equal("world-map.location.place-a", Assert.Single(bridge.Saved).Id);
    }

    [Fact]
    public void SaveFailure_DoesNotChangeMapKnowledgeLink()
    {
        WorldMapPlace place = Place("place-a", "Emerald Forest", "world-map.location.place-a");
        var bridge = new FakeBridge
        {
            IsAvailable = true,
            SaveStatus = WorldKnowledgeBridgeSaveStatus.SaveFailed
        };
        var service = new WorldMapKnowledgeService(bridge);

        WorldMapKnowledgeSaveOutcome result = service.Save(place, Entry(place.KnowledgeId, "Edited"));

        Assert.Equal(WorldKnowledgeBridgeSaveStatus.SaveFailed, result.Status);
        Assert.Equal("world-map.location.place-a", place.KnowledgeId);
    }

    [Fact]
    public void EditingExistingEntry_ReusesTheExistingKnowledgeId()
    {
        WorldMapPlace place = Place("place-a", "Emerald Forest", "world-map.location.place-a");
        var bridge = new FakeBridge { IsAvailable = true };
        var service = new WorldMapKnowledgeService(bridge);
        WorldKnowledgeBridgeEntry draft = Entry("accidental-new-id", "Edited");

        service.Save(place, draft);

        Assert.Equal("world-map.location.place-a", Assert.Single(bridge.Saved).Id);
    }

    private static WorldMapPlace Place(string id, string name, string knowledgeId)
    {
        return new WorldMapPlace
        {
            PlaceId = id,
            DisplayName = name,
            ColorId = "bead-01",
            KnowledgeId = knowledgeId
        };
    }

    private static WorldKnowledgeBridgeEntry Entry(string id, string title)
    {
        return new WorldKnowledgeBridgeEntry
        {
            Id = id,
            Title = title,
            Content = "Content",
            Keywords = new List<string> { "forest" },
            MatchMode = WorldKnowledgeBridgeMatchMode.Any,
            Enabled = true
        };
    }

    private sealed class FakeBridge : IWorldKnowledgeEntryBridge
    {
        public bool IsAvailable { get; set; }
        public WorldKnowledgeBridgeSaveStatus SaveStatus { get; set; } = WorldKnowledgeBridgeSaveStatus.Saved;
        public Dictionary<string, WorldKnowledgeBridgeEntry> Entries { get; } = new(StringComparer.OrdinalIgnoreCase);
        public List<WorldKnowledgeBridgeEntry> Saved { get; } = new();
        public int GetEntryCalls { get; private set; }

        public WorldKnowledgeBridgeEntry? GetEntry(string knowledgeId)
        {
            this.GetEntryCalls++;
            return this.Entries.TryGetValue(knowledgeId, out WorldKnowledgeBridgeEntry? entry) ? entry : null;
        }

        public WorldKnowledgeBridgeSaveResult SaveEntry(WorldKnowledgeBridgeEntry entry)
        {
            if (!this.IsAvailable)
                return new WorldKnowledgeBridgeSaveResult { Status = WorldKnowledgeBridgeSaveStatus.Unavailable };
            if (this.SaveStatus != WorldKnowledgeBridgeSaveStatus.Saved)
                return new WorldKnowledgeBridgeSaveResult { Status = this.SaveStatus };

            WorldKnowledgeBridgeEntry copy = entry.Clone();
            this.Entries[copy.Id] = copy;
            this.Saved.Add(copy);
            return new WorldKnowledgeBridgeSaveResult { Status = WorldKnowledgeBridgeSaveStatus.Saved, Entry = copy };
        }

        public WorldKnowledgeBridgePreview Preview(string npcName, string text)
        {
            return new WorldKnowledgeBridgePreview();
        }
    }
}