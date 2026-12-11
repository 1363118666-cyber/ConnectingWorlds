namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public enum TravelReturnOutcome
{
    Success = 0,
    NoActiveTrip = 1,
    InvalidOrder = 2,
    RequestPersistenceFailed = 3,
    WarpFailed = 4,
    CompleteFailed = 5,
    FinalPersistenceFailed = 6
}