namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public enum TravelOrderStatus
{
    Scheduled = 0,
    WaitingForDeparture = 1,
    Active = 2,
    Completed = 3,
    CancelledRefunded = 4,
    NoShow = 5,
    InvalidCancelled = 6,
    ReturnPending = 7
}