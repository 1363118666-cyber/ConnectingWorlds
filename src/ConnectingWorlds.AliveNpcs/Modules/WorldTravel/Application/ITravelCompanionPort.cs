using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public interface ITravelCompanionPort
{
    bool AreAvailable(IReadOnlyList<string> names, out string error);
    bool Attach(IReadOnlyList<string> names, out string error);
    void DetachAndRestore(IReadOnlyList<string> names);
}