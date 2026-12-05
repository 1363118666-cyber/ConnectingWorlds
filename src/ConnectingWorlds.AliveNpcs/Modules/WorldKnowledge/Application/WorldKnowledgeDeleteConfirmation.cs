using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>Tracks which selected entry is waiting for a second delete click.</summary>
internal sealed class WorldKnowledgeDeleteConfirmation
{
    private string? pendingId;

    public bool IsPendingFor(string? entryId)
    {
        return entryId != null
            && this.pendingId != null
            && string.Equals(this.pendingId, entryId, StringComparison.OrdinalIgnoreCase);
    }

    public bool Request(string entryId)
    {
        if (this.IsPendingFor(entryId))
        {
            this.pendingId = null;
            return true;
        }

        this.pendingId = entryId;
        return false;
    }

    public void Reset()
    {
        this.pendingId = null;
    }
}