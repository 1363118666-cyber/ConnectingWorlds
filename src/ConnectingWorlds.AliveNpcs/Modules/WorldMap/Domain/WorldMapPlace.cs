namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

public enum WorldMapPlaceError
{
    None = 0,
    InvalidName = 1,
    NameTooLong = 2,
    DuplicateName = 3,
    InvalidPlaceId = 4,
    DuplicatePlaceId = 5,
    InvalidColor = 6,
    ColorInUse = 7,
    PlaceLimit = 8,
    NotFound = 9
}

public sealed class WorldMapPlace
{
    public const int MaxDisplayNameLength = 32;

    public string PlaceId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string ColorId { get; set; } = "";
    public string KnowledgeId { get; set; } = "";
}