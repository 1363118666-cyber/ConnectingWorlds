using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public interface ITravelWorldPort
{
    bool CanWarpTo(TravelDestination destination, out string error);
    bool IsPlayerAt(TravelDestination destination);
    bool WarpPlayer(TravelDestination destination, out string error);
    bool WarpPlayerHome(out string error);
}