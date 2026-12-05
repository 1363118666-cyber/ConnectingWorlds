using System;
using System.Collections.Generic;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class WorldEffectRegistry
{
    private readonly Dictionary<string, IWorldEffectHandler> Handlers = new(StringComparer.OrdinalIgnoreCase);

    public void Register(IWorldEffectHandler handler)
    {
        if (handler is null)
            throw new ArgumentNullException(nameof(handler));
        this.Handlers[handler.HandlerId] = handler;
    }

    public IWorldEffectHandler? Get(string handlerId)
    {
        if (string.IsNullOrWhiteSpace(handlerId))
            return null;
        return this.Handlers.TryGetValue(handlerId.Trim(), out IWorldEffectHandler? handler)
            ? handler
            : null;
    }

    public bool CanPlan(WorldEffectPlanContext context)
    {
        return this.Get(context.Branch.HandlerId)?.CanPlan(context) == true;
    }

    public WorldEffectPlan? TryPlan(WorldEffectPlanContext context)
    {
        return this.Get(context.Branch.HandlerId)?.TryPlan(context);
    }
}
