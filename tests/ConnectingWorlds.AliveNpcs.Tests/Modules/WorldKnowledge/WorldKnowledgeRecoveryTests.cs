using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldKnowledgeRecoveryTests
{
    [Fact]
    public void LoadPrefersTheRecoveryCacheForTheCurrentSave()
    {
        var persistence = new FakeWorldKnowledgePersistence();
        persistence.SaveData[WorldKnowledgeSaveKeys.Library] = Library("saved");
        persistence.UnsavedCache = new WorldKnowledgeUnsavedCacheData
        {
            PendingBySave = new Dictionary<string, WorldKnowledgeSaveData>
            {
                ["save-a"] = Library("recovered"),
                ["save-b"] = Library("other-save")
            }
        };
        var store = new WorldKnowledgeStore(persistence);

        store.Load("save-a");

        Assert.Equal("recovered", Assert.Single(store.SnapshotEntries()).Content);
        Assert.Equal(
            "recovered",
            Assert.Single(persistence.SaveData[WorldKnowledgeSaveKeys.Library].Entries).Content);
    }

    [Fact]
    public void SaveUpdatesBothSaveDataAndTheRecoveryCache()
    {
        var persistence = new FakeWorldKnowledgePersistence();
        persistence.SaveData[WorldKnowledgeSaveKeys.Library] = Library("saved");
        persistence.UnsavedCache = new WorldKnowledgeUnsavedCacheData
        {
            PendingBySave = new Dictionary<string, WorldKnowledgeSaveData>
            {
                ["save-b"] = Library("other-save")
            }
        };
        var store = new WorldKnowledgeStore(persistence);
        store.Load("save-a");

        store.ReplaceEntries(Library("edited").Entries);

        Assert.True(store.Save());
        Assert.Equal(
            "edited",
            Assert.Single(persistence.SaveData[WorldKnowledgeSaveKeys.Library].Entries).Content);
        Assert.Equal(
            "edited",
            Assert.Single(persistence.UnsavedCache!.PendingBySave["save-a"].Entries).Content);
        Assert.Equal(
            "other-save",
            Assert.Single(persistence.UnsavedCache.PendingBySave["save-b"].Entries).Content);
    }
    [Fact]
    public void SuccessfulGameSaveClearsOnlyTheCurrentSavesRecoveryCache()
    {
        var persistence = new FakeWorldKnowledgePersistence();
        persistence.UnsavedCache = new WorldKnowledgeUnsavedCacheData
        {
            PendingBySave = new Dictionary<string, WorldKnowledgeSaveData>
            {
                ["save-a"] = Library("current-save"),
                ["save-b"] = Library("other-save")
            }
        };
        var store = new WorldKnowledgeStore(persistence);
        store.Load("save-a");

        store.ClearRecoveryCacheAfterSuccessfulSave();

        Assert.False(persistence.UnsavedCache!.PendingBySave.ContainsKey("save-a"));
        Assert.Equal(
            "other-save",
            Assert.Single(persistence.UnsavedCache.PendingBySave["save-b"].Entries).Content);
    }
    [Fact]
    public void RecoveryRestoresEntriesCategoriesAndStarterMarkers()
    {
        var persistence = new FakeWorldKnowledgePersistence();
        var cached = Library("recovered");
        cached.CustomCategories.Add(new WorldKnowledgeCategoryDefinition
        {
            Id = "custom-people",
            Name = "People"
        });
        cached.Entries[0].CategoryId = "custom-people";
        cached.SeededDefaultIds.Add("world-channel-locations");
        persistence.UnsavedCache = new WorldKnowledgeUnsavedCacheData
        {
            PendingBySave = new Dictionary<string, WorldKnowledgeSaveData>
            {
                ["save-a"] = cached
            }
        };
        var store = new WorldKnowledgeStore(persistence);

        store.Load("save-a");

        WorldKnowledgeSaveData restored = persistence.SaveData[WorldKnowledgeSaveKeys.Library];
        Assert.Equal(WorldKnowledgeSaveData.CurrentSchemaVersion, restored.SchemaVersion);
        Assert.Equal("custom-people", Assert.Single(restored.Entries).CategoryId);
        Assert.Equal("custom-people", Assert.Single(restored.CustomCategories).Id);
        Assert.Equal("world-channel-locations", Assert.Single(restored.SeededDefaultIds));
    }
    [Fact]
    public void ReplaceEntriesAndSaveRollsBackTheInMemoryStateWhenPersistenceFails()
    {
        var persistence = new FakeWorldKnowledgePersistence();
        persistence.SaveData[WorldKnowledgeSaveKeys.Library] = Library("original");
        var store = new WorldKnowledgeStore(persistence);
        store.Load("save-a");
        persistence.FailSaveWrites = true;

        bool saved = store.ReplaceEntriesAndSave(Library("edited").Entries);

        Assert.False(saved);
        Assert.Equal("original", Assert.Single(store.SnapshotEntries()).Content);
    }
    private static WorldKnowledgeSaveData Library(string content)
    {
        return new WorldKnowledgeSaveData
        {
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "entry",
                    CategoryId = WorldKnowledgeCategoryIds.Other,
                    Content = content,
                    Keywords = new List<string> { "entry" }
                }
            }
        };
    }

    private sealed class FakeWorldKnowledgePersistence : IWorldKnowledgePersistence
    {
        public Dictionary<string, WorldKnowledgeSaveData> SaveData { get; } = new();
        public WorldKnowledgeUnsavedCacheData? UnsavedCache { get; set; }
        public List<string> Errors { get; } = new();
        public bool FailSaveWrites { get; set; }

        public WorldKnowledgeSaveData? ReadSaveData(string key)
        {
            return this.SaveData.TryGetValue(key, out WorldKnowledgeSaveData? data)
                ? data
                : null;
        }

        public void WriteSaveData(string key, WorldKnowledgeSaveData data)
        {
            if (this.FailSaveWrites)
                throw new InvalidOperationException("simulated save failure");

            this.SaveData[key] = data;
        }

        public WorldKnowledgeUnsavedCacheData? ReadUnsavedCache(string key)
        {
            return this.UnsavedCache;
        }

        public void WriteUnsavedCache(string key, WorldKnowledgeUnsavedCacheData data)
        {
            this.UnsavedCache = data;
        }

        public void LogError(string message)
        {
            this.Errors.Add(message);
        }
    }
}