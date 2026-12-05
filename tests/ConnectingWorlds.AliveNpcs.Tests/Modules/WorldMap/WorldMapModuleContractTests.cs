using System;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldMap;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldMap;

public sealed class WorldMapModuleContractTests
{
    [Fact]
    public void StableModuleIds_MatchTheHandoff()
    {
        Assert.Equal("world-map", WorldMapModuleInfo.SaveKey);
        Assert.Equal("WorldMap", WorldMapModuleInfo.AppId);
    }

    [Fact]
    public void SaveStore_KeepsDocumentInMemoryWhenPersistenceFails()
    {
        WorldMapDocument loaded = WorldMapDocument.CreateEmpty();
        loaded.TryCreatePlace("A", "bead-01", () => "place-a", out _, out _);
        var store = new WorldMapSaveStore(
            () => WorldMapSerializer.ToSaveData(loaded),
            _ => throw new InvalidOperationException("disk full"));

        Assert.True(store.Load());
        store.Document.TryCreatePlace("B", "bead-02", () => "place-b", out _, out _);
        Assert.False(store.Save());
        Assert.Equal(2, store.Document.Places.Count);
        Assert.Equal(WorldMapSaveStatus.SaveFailed, store.Status);
    }

    [Fact]
    public void SaveStore_RestoreLastSaved_RollsBackUnsavedInMemoryEdits()
    {
        WorldMapDocument disk = WorldMapDocument.CreateEmpty();
        disk.TryCreatePlace("Saved", "bead-01", () => "place-saved", out _, out _);
        var store = new WorldMapSaveStore(
            () => WorldMapSerializer.ToSaveData(disk),
            _ => { });

        Assert.True(store.Load());
        store.Document.TryCreatePlace("Unsaved", "bead-02", () => "place-unsaved", out _, out _);
        Assert.Equal(2, store.Document.Places.Count);

        Assert.True(store.RestoreLastSaved());

        Assert.Single(store.Document.Places);
        Assert.Equal("place-saved", store.Document.Places[0].PlaceId);
    }

    [Fact]
    public void SaveStore_RestoreLastSaved_UsesTheMostRecentSuccessfulSave()
    {
        WorldMapDocument disk = WorldMapDocument.CreateEmpty();
        var store = new WorldMapSaveStore(
            () => WorldMapSerializer.ToSaveData(disk),
            data => disk = WorldMapSerializer.TryFromSaveData(data, out WorldMapDocument parsed, out _)
                ? parsed
                : WorldMapDocument.CreateEmpty());

        Assert.True(store.Load());
        store.Document.TryCreatePlace("Saved later", "bead-01", () => "place-later", out _, out _);
        Assert.True(store.Save());
        store.Document.TryCreatePlace("Unsaved", "bead-02", () => "place-unsaved", out _, out _);

        Assert.True(store.RestoreLastSaved());
        Assert.Single(store.Document.Places);
        Assert.Equal("place-later", store.Document.Places[0].PlaceId);
    }
    [Fact]
    public void SaveStore_DoesNotOverwriteAFileThatFailedSchemaLoad()
    {
        int writes = 0;
        var store = new WorldMapSaveStore(
            () => new WorldMapSaveData { SchemaVersion = 99, Width = 64, Height = 48 },
            _ => writes++);

        Assert.True(store.Load());
        Assert.False(store.CanPersist);
        Assert.False(store.Save());
        Assert.Equal(0, writes);
        Assert.Equal(WorldMapSaveStatus.SaveFailed, store.Status);
    }
    [Fact]
    public void SaveStore_LoadException_CanStillDiscardToAnEmptyInMemoryMap()
    {
        var store = new WorldMapSaveStore(
            () => throw new InvalidOperationException("read failed"),
            _ => { });

        Assert.False(store.Load());
        Assert.False(store.CanPersist);
        Assert.True(store.RestoreLastSaved());
        Assert.Empty(store.Document.Places);
        Assert.Empty(store.Document.Places);
    }
    [Fact]
    public void SaveStore_LoadsIndependentDocumentsForIndependentSaves()
    {
        WorldMapDocument first = WorldMapDocument.CreateEmpty();
        first.TryCreatePlace("A", "bead-01", () => "place-a", out _, out _);
        new WorldMapEditor(first).Paint(new WorldMapCell(0, 0), "place-a");

        WorldMapDocument second = WorldMapDocument.CreateEmpty();
        var firstStore = new WorldMapSaveStore(
            () => WorldMapSerializer.ToSaveData(first),
            _ => { });
        var secondStore = new WorldMapSaveStore(
            () => WorldMapSerializer.ToSaveData(second),
            _ => { });

        Assert.True(firstStore.Load());
        Assert.True(secondStore.Load());
        Assert.Equal("place-a", firstStore.Document.GetPlaceId(new WorldMapCell(0, 0)));
        Assert.Null(secondStore.Document.GetPlaceId(new WorldMapCell(0, 0)));
    }
}