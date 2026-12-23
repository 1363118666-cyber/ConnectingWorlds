namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public enum PlaceDeleteClickResult
{
    None = 0,
    RequestConfirmation = 1,
    Cancelled = 2,
    Confirmed = 3
}

public sealed class PlaceDeleteConfirmation
{
    public bool IsPending { get; private set; }

    public PlaceDeleteClickResult Click(bool onDeleteButton)
    {
        if (!this.IsPending)
        {
            if (!onDeleteButton)
                return PlaceDeleteClickResult.None;
            this.IsPending = true;
            return PlaceDeleteClickResult.RequestConfirmation;
        }

        this.IsPending = false;
        return onDeleteButton
            ? PlaceDeleteClickResult.Confirmed
            : PlaceDeleteClickResult.Cancelled;
    }
}